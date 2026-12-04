using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;

namespace OneRugbyNavi2;

public static class ImageAssetCache
{
    private const int MaxImageBytes = 8 * 1024 * 1024;
    private const long MaxEntityCacheBytes = 16 * 1024 * 1024;
    private const int MaxEntityImages = 2;
    private static readonly TimeSpan CacheMaxAge = TimeSpan.FromDays(90);
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
    { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly SemaphoreSlim DownloadGate = new(4, 4);
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> EntityGates = new(StringComparer.OrdinalIgnoreCase);

    public static string? GetCachedPath(string entityId)
    {
        if (!IsValidEntityId(entityId)) return null;
        var directory = GetEntityDirectory(entityId);
        var metadata = ReadMetadata(directory);
        if (metadata is not null && IsMetadataPathValid(directory, metadata) && IsVerifiedCacheImage(metadata.FilePath))
        {
            return metadata.FilePath;
        }

        return FindExistingValidImage(directory);
    }

    public static string? GetCachedPath(string entityId, string sourceUrl)
    {
        return GetCachedPathCore(entityId, sourceUrl, allowExpired: false);
    }

    public static string? GetCachedPathForFallback(string entityId, string? sourceUrl)
    {
        if (!IsValidEntityId(entityId)) return null;
        if (string.IsNullOrWhiteSpace(sourceUrl)) return GetCachedPath(entityId);

        var directory = GetEntityDirectory(entityId);
        var metadata = ReadMetadata(directory);
        if (metadata is null) return FindExistingValidImage(directory);
        if (!IsMetadataPathValid(directory, metadata) ||
            !string.Equals(metadata.SourceUrl, sourceUrl, StringComparison.Ordinal))
        {
            return null;
        }

        return IsVerifiedCacheImage(metadata.FilePath) ? metadata.FilePath : null;
    }

    public static async Task<string?> FetchAndCacheAsync(
        string sourceUrl,
        string entityId,
        CancellationToken cancellationToken = default)
    {
        if (!TeamLogoSourceUrl.TryCreateUri(sourceUrl, out var uri) || !IsValidEntityId(entityId))
        {
            return null;
        }

        var entityDirectory = GetEntityDirectory(entityId);
        try
        {
            Directory.CreateDirectory(entityDirectory);
            var entityGate = EntityGates.GetOrAdd(entityDirectory, _ => new SemaphoreSlim(1, 1));
            await entityGate.WaitAsync(cancellationToken);
            try
            {
                await DownloadGate.WaitAsync(cancellationToken);
                try
                {
                    using var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    response.EnsureSuccessStatusCode();
                    if (response.Content.Headers.ContentLength is > MaxImageBytes)
                    {
                        return FindFallback(entityId, sourceUrl);
                    }

                    await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
                    await using var buffer = new MemoryStream();
                    var chunk = new byte[16 * 1024];
                    while (true)
                    {
                        var count = await source.ReadAsync(chunk.AsMemory(0, chunk.Length), cancellationToken);
                        if (count == 0) break;
                        if (buffer.Length + count > MaxImageBytes)
                        {
                            return FindFallback(entityId, sourceUrl);
                        }

                        await buffer.WriteAsync(chunk.AsMemory(0, count), cancellationToken);
                    }

                    var bytes = buffer.ToArray();
                    var extension = ImageSignatureValidator.GetExtension(bytes);
                    if (extension is null || !ImageBoundsValidator.IsWithinLimits(bytes))
                    {
                        return FindFallback(entityId, sourceUrl);
                    }

                    var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
                    var targetPath = Path.Combine(entityDirectory, $"{hash}{extension}");
                    if (IsVerifiedCacheImage(targetPath))
                    {
                        await WriteMetadataAsync(entityDirectory, sourceUrl, targetPath, cancellationToken);
                        PruneEntityCache(entityDirectory, targetPath);
                        return targetPath;
                    }

                    var temporaryPath = Path.Combine(entityDirectory, $".{Guid.NewGuid():N}.tmp");
                    try
                    {
                        await File.WriteAllBytesAsync(temporaryPath, bytes, cancellationToken);
                        try
                        {
                            File.Move(temporaryPath, targetPath, overwrite: true);
                        }
                        catch (IOException) when (File.Exists(targetPath))
                        {
                            // Another process may have installed the same verified content.
                        }

                        if (!IsVerifiedCacheImage(targetPath)) return FindFallback(entityId, sourceUrl);
                        await WriteMetadataAsync(entityDirectory, sourceUrl, targetPath, cancellationToken);
                        PruneEntityCache(entityDirectory, targetPath);
                        return targetPath;
                    }
                    finally
                    {
                        if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                    }
                }
                finally
                {
                    DownloadGate.Release();
                }
                }
            finally { entityGate.Release(); }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return FindFallback(entityId, sourceUrl);
        }
    }

    private static string GetEntityDirectory(string entityId)
        => Path.Combine(AppServices.Database.AppDataRoot, "cache", "images", "teams", entityId);

    private static bool IsValidEntityId(string entityId)
        => !string.IsNullOrWhiteSpace(entityId) && entityId.All(char.IsAsciiDigit);

    private static string? FindFallback(string entityId, string sourceUrl)
        => GetCachedPathForFallback(entityId, sourceUrl);

    private static string? GetCachedPathCore(string entityId, string sourceUrl, bool allowExpired)
    {
        if (string.IsNullOrWhiteSpace(sourceUrl) || !IsValidEntityId(entityId)) return null;
        var directory = GetEntityDirectory(entityId);
        var metadata = ReadMetadata(directory);
        if (metadata is null || !IsMetadataPathValid(directory, metadata) ||
            !string.Equals(metadata.SourceUrl, sourceUrl, StringComparison.Ordinal) ||
            !allowExpired && DateTimeOffset.UtcNow - metadata.CachedAt > CacheMaxAge)
        {
            return null;
        }

        return IsVerifiedCacheImage(metadata.FilePath) ? metadata.FilePath : null;
    }

    private static CacheMetadata? ReadMetadata(string directory)
    {
        try
        {
            var metadataPath = Path.Combine(directory, "source.json");
            return File.Exists(metadataPath)
                ? JsonSerializer.Deserialize<CacheMetadata>(File.ReadAllText(metadataPath))
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsMetadataPathValid(string directory, CacheMetadata metadata)
        => !string.IsNullOrWhiteSpace(metadata.SourceUrl) &&
           !string.IsNullOrWhiteSpace(metadata.FilePath) &&
           string.Equals(Path.GetDirectoryName(metadata.FilePath), directory, StringComparison.OrdinalIgnoreCase);

    private static async Task WriteMetadataAsync(string directory, string sourceUrl, string filePath, CancellationToken cancellationToken)
    {
        try
        {
            var metadataPath = Path.Combine(directory, "source.json");
            var tempPath = metadataPath + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                await File.WriteAllTextAsync(tempPath, JsonSerializer.Serialize(new CacheMetadata(sourceUrl, DateTimeOffset.UtcNow, filePath)), cancellationToken);
                File.Move(tempPath, metadataPath, true);
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // The downloaded image remains usable even if metadata storage fails.
        }
    }

    private static string? FindExistingValidImage(string directory)
    {
        try
        {
            if (!Directory.Exists(directory)) return null;
            foreach (var path in Directory.EnumerateFiles(directory).OrderBy(Path.GetFileName, StringComparer.Ordinal))
            {
                try
                {
                    if (IsVerifiedCacheImage(path)) return path;
                }
                catch
                {
                    // Keep failed or unreadable files intact; simply do not use them.
                }
            }
        }
        catch
        {
            // Cache failure must not remove or block the fallback badge.
        }

        return null;
    }

    private static bool IsVerifiedCacheImage(string path) => CachedImageValidator.IsVerified(path, MaxImageBytes);

    private static void PruneEntityCache(string directory, string currentPath)
    {
        try
        {
            var images = Directory.EnumerateFiles(directory)
                .Where(path => Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".gif" or ".webp")
                .Select(path => new FileInfo(path))
                .OrderByDescending(file => string.Equals(file.FullName, currentPath, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(file => file.LastWriteTimeUtc)
                .ToArray();
            long total = 0;
            var kept = 0;
            foreach (var image in images)
            {
                if (kept < MaxEntityImages && total + image.Length <= MaxEntityCacheBytes)
                {
                    total += image.Length;
                    kept++;
                    continue;
                }
                if (!string.Equals(image.FullName, currentPath, StringComparison.OrdinalIgnoreCase)) image.Delete();
            }
        }
        catch
        {
            // Cache cleanup failures do not affect the downloaded image or the schedule.
        }
    }

    private sealed record CacheMetadata(string SourceUrl, DateTimeOffset CachedAt, string FilePath);
}
