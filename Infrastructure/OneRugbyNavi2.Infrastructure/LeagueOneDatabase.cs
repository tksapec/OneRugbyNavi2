using Microsoft.Data.Sqlite;
using System.Globalization;

namespace OneRugbyNavi2;

public sealed class LeagueOneDatabase
{
    private static readonly SemaphoreSlim InitializationGate = new(1, 1);
    private bool _initialized;
    private readonly Func<string, Task<Stream>> _openPackageFileAsync;
    private readonly ReplacementFileOperations _replacementFileOperations;
    private long _initializedDatabaseLength;
    private DateTime _initializedDatabaseWriteTimeUtc;
    public const string DatabaseFileName = "leagueone.db";
    public const string SeedDatabaseFileName = "leagueone_seed.db";
    private const string CacheManifestFileName = "cache_manifest.txt";
    private const string CacheVersionFileName = ".cache_seed_version";
    private const string SupportedDatabaseSchemaVersion = "1";

    public string AppDataRoot { get; }

    private string DatabasePath => Path.Combine(AppDataRoot, DatabaseFileName);
    private string CacheRoot => Path.Combine(AppDataRoot, "cache");

    public LeagueOneDatabase(string appDataRoot, Func<string, Task<Stream>> openPackageFileAsync)
        : this(appDataRoot, openPackageFileAsync, ReplacementFileOperations.Default)
    {
    }

    internal LeagueOneDatabase(string appDataRoot, Func<string, Task<Stream>> openPackageFileAsync,
        ReplacementFileOperations replacementFileOperations)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appDataRoot);
        AppDataRoot = Path.GetFullPath(appDataRoot);
        _openPackageFileAsync = openPackageFileAsync ?? throw new ArgumentNullException(nameof(openPackageFileAsync));
        _replacementFileOperations = replacementFileOperations ?? throw new ArgumentNullException(nameof(replacementFileOperations));
    }

    public async Task InitializeAsync()
    {
        await InitializationGate.WaitAsync();
        try
        {
            if (_initialized && File.Exists(DatabasePath))
            {
                var current = new FileInfo(DatabasePath);
                if (current.Length == _initializedDatabaseLength && current.LastWriteTimeUtc == _initializedDatabaseWriteTimeUtc) return;
            }
            Directory.CreateDirectory(AppDataRoot);
            RestoreDatabaseFromBackupIfMissing();
            var seedTempPath = Path.Combine(AppDataRoot, "leagueone_seed_compare.tmp.db");
            await CopyPackageFileAsync(SeedDatabaseFileName, seedTempPath);

            var seedVersion = ReadSeedDatabaseVersion(seedTempPath);
            var shouldReplace = !File.Exists(DatabasePath) || IsSeedNewer(seedVersion, DatabasePath);
            if (shouldReplace)
            {
                _ = ReadAndValidateDatabaseVersion(seedTempPath);
                if (File.Exists(DatabasePath)) ClearDatabaseConnectionPool(DatabasePath);
                ReplaceDatabase(seedTempPath, DatabasePath, _replacementFileOperations);
                CleanupOldDatabaseBackups();
            }
            else if (File.Exists(seedTempPath))
            {
                File.Delete(seedTempPath);
            }

            await EnsureCacheAsync(force: shouldReplace);
            _initialized = true;
            var database = new FileInfo(DatabasePath);
            _initializedDatabaseLength = database.Length;
            _initializedDatabaseWriteTimeUtc = database.LastWriteTimeUtc;
        }
        finally
        {
            InitializationGate.Release();
        }
    }

    public string GetDatabasePath() => DatabasePath;

    public async Task<DatabaseSummary> GetSummaryAsync()
    {
        await InitializeAsync();
        await using var connection = CreateConnection();
        await connection.OpenAsync();

        return new DatabaseSummary(
            await CountAsync(connection, "teams"),
            await CountAsync(connection, "matches"),
            await CountAsync(connection, "asset_files"),
            await ReadBuildTimestampSettingAsync(connection) ?? "");
    }

    public async Task<string> GetBuildTimestampTextAsync()
    {
        await InitializeAsync();
        await using var connection = CreateConnection();
        await connection.OpenAsync();

        return FormatSettingTimestamp(await ReadBuildTimestampSettingAsync(connection));
    }

    public async Task<ScheduleFetcher.FetchAllResult> GetScheduleAsync()
    {
        await InitializeAsync();
        var div1 = new List<ScheduleFetcher.Item>();
        var div2 = new List<ScheduleFetcher.Item>();
        var div3 = new List<ScheduleFetcher.Item>();

        await using var connection = CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COALESCE(d.division_code, ''),
                   COALESCE(m.stage_name, m.round_name, ''),
                   COALESCE(m.match_date, ''),
                   COALESCE(m.kickoff_time, ''),
                   COALESCE(m.conference, ''),
                   COALESCE(m.home_team_text, ht.team_name, m.home_seed_text, ''),
                   COALESCE(m.away_team_text, at.team_name, m.away_seed_text, ''),
                   COALESCE(m.pref, ''),
                   COALESCE(m.venue, ''),
                   m.home_score,
                   m.away_score,
                   COALESCE(m.status, ''),
                   COALESCE(m.match_info_url, ''),
                   COALESCE(m.report_url, '')
            FROM matches m
            LEFT JOIN divisions d ON d.id = m.division_id
            LEFT JOIN teams ht ON ht.id = m.home_team_id
            LEFT JOIN teams at ON at.id = m.away_team_id
            WHERE COALESCE(m.home_team_text, ht.team_name, m.home_seed_text, '') <> ''
              AND COALESCE(m.away_team_text, at.team_name, m.away_seed_text, '') <> ''
              AND (COALESCE(m.match_date, '') <> '' OR COALESCE(m.stage_name, m.round_name, '') <> '')
            ORDER BY m.match_date, m.kickoff_time, m.id
            """;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var item = new ScheduleFetcher.Item
            {
                Division = NormalizeDivisionCode(reader.GetString(0)),
                Round = reader.GetString(1),
                Date = FormatMatchDate(reader.GetString(2)),
                Kickoff = reader.GetString(3),
                Conference = reader.GetString(4),
                Home = reader.GetString(5),
                Away = reader.GetString(6),
                Pref = reader.GetString(7),
                Venue = reader.GetString(8),
                HomeScore = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                AwayScore = reader.IsDBNull(10) ? null : reader.GetInt32(10),
                Status = reader.GetString(11),
                MatchInfoUrl = reader.GetString(12),
                ReportUrl = reader.GetString(13)
            };

            switch (item.Division)
            {
                case "DIV2":
                    div2.Add(item);
                    break;
                case "DIV3":
                    div3.Add(item);
                    break;
                default:
                    div1.Add(item);
                    break;
            }
        }

        return new ScheduleFetcher.FetchAllResult
        {
            Div1 = div1,
            Div2 = div2,
            Div3 = div3
        };
    }

    private static async Task<int> CountAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task<string?> ReadSettingAsync(SqliteConnection connection, string key)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM app_settings WHERE key = $key";
        command.Parameters.AddWithValue("$key", key);
        return (await command.ExecuteScalarAsync()) as string;
    }

    private static async Task<string?> ReadBuildTimestampSettingAsync(SqliteConnection connection)
    {
        return await ReadSettingAsync(connection, "last_full_build_at")
            ?? await ReadSettingAsync(connection, "generated_at")
            ?? await ReadSettingAsync(connection, "last_generated_at");
    }

    private static string FormatSettingTimestamp(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "-";
        }

        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp)
            ? timestamp.ToLocalTime().ToString("yyyy/MM/dd HH:mm")
            : value.Trim();
    }

    private SqliteConnection CreateConnection() => new($"Data Source={DatabasePath}");

    private async Task CopyPackageFileAsync(string packagePath, string destinationPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        await using var source = await _openPackageFileAsync(packagePath);
        await using var destination = File.Create(destinationPath);
        await source.CopyToAsync(destination);
    }

    private static void ReplaceDatabase(string seedPath, string databasePath, ReplacementFileOperations fileOperations)
    {
        var backupPath = File.Exists(databasePath) ? CreateDatabaseBackup(databasePath, fileOperations) : null;
        try
        {
            // The validated seed and destination are both under AppDataRoot, so replacement stays on one
            // filesystem and does not delete the old path before the rename-style move.
            fileOperations.ReplaceDatabase(seedPath, databasePath);
            if (!IsDatabaseUsable(databasePath))
                throw new InvalidDataException("The replacement league-one database failed post-replacement validation.");
        }
        catch (Exception replacementException)
        {
            if (backupPath is not null && !IsDatabaseUsable(databasePath))
            {
                try
                {
                    RestoreDatabaseFromBackup(backupPath, databasePath, fileOperations);
                }
                catch (Exception restoreException)
                {
                    throw new IOException(
                        $"The league-one database replacement failed and recovery failed; the recovery backup was retained at '{backupPath}'.",
                        new AggregateException(replacementException, restoreException));
                }
            }

            throw;
        }
    }

    private static string CreateDatabaseBackup(string databasePath, ReplacementFileOperations fileOperations)
    {
        var backupPath = $"{databasePath}.backup-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.db";
        var temporaryPath = $"{backupPath}.tmp-{Guid.NewGuid():N}";
        try
        {
            fileOperations.CopyBackup(databasePath, temporaryPath);
            if (new FileInfo(databasePath).Length != new FileInfo(temporaryPath).Length ||
                !string.Equals(ComputeFileSha256(databasePath), ComputeFileSha256(temporaryPath), StringComparison.Ordinal))
                throw new InvalidDataException("The league-one database backup does not match the source database.");

            File.Move(temporaryPath, backupPath);
            return backupPath;
        }
        catch
        {
            TryDelete(temporaryPath);
            throw;
        }
    }

    private void RestoreDatabaseFromBackupIfMissing()
    {
        if (File.Exists(DatabasePath)) return;

        var backupPaths = Directory.EnumerateFiles(AppDataRoot, $"{DatabaseFileName}.backup-*.db")
            .OrderByDescending(GetBackupCreationTimeUtc)
            .ThenByDescending(Path.GetFileName, StringComparer.Ordinal).ToArray();
        foreach (var backupPath in backupPaths)
        {
            if (!IsDatabaseUsable(backupPath)) continue;
            try
            {
                RestoreDatabaseFromBackup(backupPath, DatabasePath, _replacementFileOperations);
                return;
            }
            catch (Exception ex)
            {
                throw new IOException(
                    $"A valid league-one database recovery backup could not be restored; the backup was retained at '{backupPath}'.", ex);
            }
        }
    }

    private void CleanupOldDatabaseBackups()
    {
        try
        {
            if (!IsDatabaseUsable(DatabasePath)) return;
            var validBackups = Directory.EnumerateFiles(AppDataRoot, $"{DatabaseFileName}.backup-*.db")
                .Where(IsDatabaseUsable)
                .OrderByDescending(GetBackupCreationTimeUtc)
                .ThenByDescending(Path.GetFileName, StringComparer.Ordinal)
                .ToArray();
            foreach (var obsoletePath in validBackups.Skip(2)) TryDelete(obsoletePath);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static DateTime GetBackupCreationTimeUtc(string path)
    {
        const string marker = ".backup-";
        var fileName = Path.GetFileName(path);
        var markerIndex = fileName.IndexOf(marker, StringComparison.Ordinal);
        var timestampStart = markerIndex + marker.Length;
        if (markerIndex >= 0 && fileName.Length >= timestampStart + 17)
        {
            var timestamp = fileName.AsSpan(timestampStart, 17);
            if (DateTime.TryParseExact(timestamp, "yyyyMMddHHmmssfff", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var createdAt))
                return createdAt;
        }

        // Legacy backups without the timestamp convention retain their previous ordering fallback.
        return File.GetLastWriteTimeUtc(path);
    }

    private static void RestoreDatabaseFromBackup(string backupPath, string databasePath,
        ReplacementFileOperations fileOperations)
    {
        var restoreTempPath = $"{databasePath}.restore-{Guid.NewGuid():N}.tmp";
        try
        {
            File.Copy(backupPath, restoreTempPath);
            _ = ReadAndValidateDatabaseVersion(restoreTempPath);
            fileOperations.RestoreDatabase(restoreTempPath, databasePath);
        }
        finally
        {
            TryDelete(restoreTempPath);
        }
    }

    private static bool IsDatabaseUsable(string path)
    {
        if (!File.Exists(path)) return false;
        try
        {
            _ = ReadAndValidateDatabaseVersion(path);
            return true;
        }
        catch (Exception ex) when (ex is SqliteException or InvalidDataException or IOException)
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static string ComputeFileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
    }

    private static void ClearDatabaseConnectionPool(string databasePath)
    {
        using var connection = new SqliteConnection($"Data Source={databasePath}");
        SqliteConnection.ClearPool(connection);
    }

    private static DatabaseVersion ReadAndValidateDatabaseVersion(string path)
    {
        try
        {
            return ReadDatabaseVersion(path, validateIntegrity: true);
        }
        catch (Exception ex) when (ex is SqliteException or InvalidDataException)
        {
            throw new InvalidDataException($"The database file is not a complete readable SQLite database: '{path}'.", ex);
        }
    }

    private static DatabaseVersion ReadSeedDatabaseVersion(string path)
    {
        try
        {
            return ReadDatabaseVersion(path);
        }
        catch (SqliteException ex)
        {
            throw new InvalidDataException($"The packaged seed is not a readable SQLite database: '{path}'.", ex);
        }
    }

    private static bool IsSeedNewer(DatabaseVersion seedVersion, string databasePath)
    {
        DatabaseVersion currentVersion;
        try
        {
            currentVersion = ReadDatabaseVersion(databasePath);
        }
        catch
        {
            return true;
        }

        return seedVersion.CompareTo(currentVersion) > 0;
    }

    private static DatabaseVersion ReadDatabaseVersion(string path, bool validateIntegrity = false)
    {
        using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        connection.Open();
        if (validateIntegrity)
        {
            using var integrityCommand = connection.CreateCommand();
            integrityCommand.CommandText = "PRAGMA quick_check(1)";
            if (!string.Equals(integrityCommand.ExecuteScalar() as string, "ok", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("SQLite quick_check did not report a complete database.");
        }

        RequireColumns(connection, "app_settings", "key", "value");
        RequireColumns(connection, "asset_files", "id");
        RequireColumns(connection, "teams", "id", "team_name");
        RequireColumns(connection, "divisions", "id", "division_code");
        RequireColumns(connection, "matches", "id", "division_id", "stage_name", "round_name", "match_date", "kickoff_time",
            "conference", "home_team_id", "away_team_id", "home_team_text", "away_team_text", "home_seed_text", "away_seed_text",
            "pref", "venue", "home_score", "away_score", "status", "match_info_url", "report_url");

        string Setting(string key)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT value FROM app_settings WHERE key = $key";
            command.Parameters.AddWithValue("$key", key);
            return command.ExecuteScalar() as string ?? "";
        }

        var builtAt = Setting("last_full_build_at");
        var builderVersion = Setting("builder_version");
        var schemaVersion = Setting("database_schema_version");
        if (!DateTimeOffset.TryParse(builtAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out _) ||
            !IsDottedVersion(builderVersion) || !string.Equals(schemaVersion, SupportedDatabaseSchemaVersion, StringComparison.Ordinal))
            throw new InvalidDataException("The database build/version metadata is missing, malformed, or unsupported.");
        return new DatabaseVersion(builtAt, builderVersion, schemaVersion);
    }

    private static void RequireColumns(SqliteConnection connection, string table, params string[] requiredColumns)
    {
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info(\"{table}\");";
        using var reader = command.ExecuteReader();
        while (reader.Read()) columns.Add(reader.GetString(1));
        if (requiredColumns.Any(column => !columns.Contains(column)))
            throw new InvalidDataException($"The database is missing required columns in table '{table}'.");
    }

    private static bool IsDottedVersion(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var parts = value.Split('.');
        return parts.Length >= 2 && parts.All(part => int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out _));
    }

    private async Task EnsureCacheAsync(bool force)
    {
        var seedVersion = ReadDatabaseVersion(DatabasePath).ToString();
        var markerPath = Path.Combine(CacheRoot, CacheVersionFileName);
        if (!force && File.Exists(markerPath) && File.ReadAllText(markerPath).Trim() == seedVersion)
        {
            return;
        }

        // A missing marker makes an interrupted refresh retry every packaged asset.
        if (File.Exists(markerPath)) File.Delete(markerPath);

        await using var manifestStream = await _openPackageFileAsync(CacheManifestFileName);
        using var reader = new StreamReader(manifestStream);
        while (await reader.ReadLineAsync() is { } packagePath)
        {
            if (string.IsNullOrWhiteSpace(packagePath))
            {
                continue;
            }

            var destinationPath = Path.Combine(AppDataRoot, packagePath.Replace('/', Path.DirectorySeparatorChar));
            await CopyPackageFileAsync(packagePath, destinationPath);
        }

        Directory.CreateDirectory(CacheRoot);
        await File.WriteAllTextAsync(markerPath, seedVersion);
    }

    private static string NormalizeDivisionCode(string value)
    {
        return value.Replace("DIVISION ", "DIV", StringComparison.OrdinalIgnoreCase).Trim().ToUpperInvariant();
    }

    private static string FormatMatchDate(string value)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return $"{date.Month}月{date.Day}日";
        }

        return value;
    }
}

internal sealed record ReplacementFileOperations(
    Action<string, string> CopyBackup,
    Action<string, string> ReplaceDatabase,
    Action<string, string> RestoreDatabase)
{
    internal static ReplacementFileOperations Default { get; } = new(
        (source, destination) => File.Copy(source, destination),
        (source, destination) => File.Move(source, destination, overwrite: true),
        (source, destination) => File.Move(source, destination, overwrite: true));
}

public sealed record DatabaseSummary(int Teams, int Matches, int Assets, string GeneratedAt);

internal sealed record DatabaseVersion(string LastFullBuildAt, string BuilderVersion, string SchemaVersion) : IComparable<DatabaseVersion>
{
    public int CompareTo(DatabaseVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        var dateCompare = CompareDate(LastFullBuildAt, other.LastFullBuildAt);
        if (dateCompare != 0)
        {
            return dateCompare;
        }

        var builderCompare = CompareDottedVersion(BuilderVersion, other.BuilderVersion);
        if (builderCompare != 0)
        {
            return builderCompare;
        }

        return CompareDottedVersion(SchemaVersion, other.SchemaVersion);
    }

    public override string ToString() => $"{LastFullBuildAt}|{BuilderVersion}|{SchemaVersion}";

    private static int CompareDate(string left, string right)
    {
        var hasLeft = DateTimeOffset.TryParse(left, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var leftDate);
        var hasRight = DateTimeOffset.TryParse(right, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var rightDate);
        return (hasLeft, hasRight) switch
        {
            (true, true) => leftDate.CompareTo(rightDate),
            (true, false) => 1,
            (false, true) => -1,
            _ => 0
        };
    }

    private static int CompareDottedVersion(string left, string right)
    {
        var leftParts = ParseVersion(left);
        var rightParts = ParseVersion(right);
        var count = Math.Max(leftParts.Length, rightParts.Length);
        for (var i = 0; i < count; i++)
        {
            var l = i < leftParts.Length ? leftParts[i] : 0;
            var r = i < rightParts.Length ? rightParts[i] : 0;
            if (l != r)
            {
                return l.CompareTo(r);
            }
        }

        return 0;
    }

    private static int[] ParseVersion(string value)
    {
        return value
            .Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => int.TryParse(part, out var number) ? number : 0)
            .ToArray();
    }
}
