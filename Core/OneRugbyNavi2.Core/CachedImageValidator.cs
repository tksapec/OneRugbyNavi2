using System.Security.Cryptography;

namespace OneRugbyNavi2;

/// <summary>Validates a cached image against its content-addressed filename and decode bounds.</summary>
public static class CachedImageValidator
{
    public static bool IsVerified(string path, long maximumBytes)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length <= 0 || file.Length > maximumBytes) return false;
            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension is not (".png" or ".jpg" or ".gif" or ".webp")) return false;
            var expectedHash = Path.GetFileNameWithoutExtension(path);
            if (expectedHash.Length != 64 || expectedHash.Any(character => !Uri.IsHexDigit(character))) return false;
            var bytes = File.ReadAllBytes(path);
            return string.Equals(ImageSignatureValidator.GetExtension(bytes), extension, StringComparison.Ordinal) &&
                   ImageBoundsValidator.IsWithinLimits(bytes) &&
                   string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expectedHash, StringComparison.OrdinalIgnoreCase);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (ArgumentException) { return false; }
    }
}
