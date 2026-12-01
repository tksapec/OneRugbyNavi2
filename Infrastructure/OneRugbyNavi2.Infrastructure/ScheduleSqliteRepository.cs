using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace OneRugbyNavi2.Infrastructure;

public sealed record ScheduleCategoryWrite(string Category, string PayloadJson, int ItemCount, bool Succeeded,
    string? Error = null, bool IsPartial = false);
public sealed record ScheduleCategorySnapshot(string Category, string PayloadJson, int ItemCount, bool IsPartial,
    DateTimeOffset? LastAttemptAtUtc, DateTimeOffset? LastSuccessAtUtc, string? LastFailure);
public sealed record ScheduleSeasonSnapshot(string SeasonKey, string SeasonLabel, IReadOnlyDictionary<string, ScheduleCategorySnapshot> Categories)
{
    public DateTimeOffset? LastSuccessAtUtc => Categories.Values.Where(row => row.LastSuccessAtUtc.HasValue)
        .Select(row => row.LastSuccessAtUtc).Max();
    public bool IsPartial => Categories.Values.Any(row => row.IsPartial || row.LastSuccessAtUtc is null);
    public bool HasSuccessfulEmptyCategory => Categories.Values.Any(row => row.LastSuccessAtUtc.HasValue && row.ItemCount == 0 && !row.IsPartial);
}

/// <summary>Versioned, per-season/category schedule snapshots. The repository owns only its explicit user-data database.</summary>
public sealed class ScheduleSqliteRepository
{
    private const int CurrentSchemaVersion = 2;
    private const int MaximumPayloadBytes = 8 * 1024 * 1024;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.Ordinal);
    private static readonly HashSet<string> Categories = new(StringComparer.Ordinal) { "D1", "D2", "D3", "Replacement", "Other" };
    private static readonly JsonDocumentOptions JsonOptions = new() { MaxDepth = 48 };
    private readonly string _databasePath;
    private readonly SemaphoreSlim _gate;

    public ScheduleSqliteRepository(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _databasePath = Path.GetFullPath(databasePath);
        _gate = Gates.GetOrAdd(_databasePath, _ => new SemaphoreSlim(1, 1));
    }

    public string DatabasePath => _databasePath;

    public Task InitializeAsync(CancellationToken cancellationToken = default)
        => WithGateAsync(() => { using var connection = Open(); EnsureSchema(connection); }, cancellationToken);

    public Task<ScheduleSeasonSnapshot?> LoadSeasonAsync(string seasonKey, CancellationToken cancellationToken = default)
    {
        ValidateSeasonKey(seasonKey);
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT season_label, category, payload_json, item_count, is_partial, schema_version, last_attempt_utc, last_success_utc, last_failure FROM schedule_snapshots WHERE season_key = $season ORDER BY category;";
            command.Parameters.AddWithValue("$season", seasonKey);
            using var reader = command.ExecuteReader();
            var categories = new Dictionary<string, ScheduleCategorySnapshot>(StringComparer.Ordinal);
            var label = "";
            while (reader.Read())
            {
                label = reader.GetString(0);
                var category = reader.GetString(1);
                var payload = reader.GetString(2);
                if (reader.GetInt32(5) != CurrentSchemaVersion || !IsValidPayload(payload, out var count) || count != reader.GetInt32(3)) continue;
                categories[category] = new ScheduleCategorySnapshot(category, payload, count, reader.GetInt32(4) != 0,
                    ParseDate(reader.IsDBNull(6) ? null : reader.GetString(6)),
                    ParseDate(reader.IsDBNull(7) ? null : reader.GetString(7)),
                    reader.IsDBNull(8) ? null : reader.GetString(8));
            }
            return categories.Count == 0 ? null : new ScheduleSeasonSnapshot(seasonKey, label, categories);
        }, cancellationToken);
    }

    public Task CommitFetchAsync(string seasonKey, string seasonLabel, IReadOnlyCollection<ScheduleCategoryWrite> updates,
        DateTimeOffset attemptedAtUtc, DateTimeOffset? succeededAtUtc = null, CancellationToken cancellationToken = default)
    {
        ValidateSeasonKey(seasonKey);
        ArgumentNullException.ThrowIfNull(updates);
        if (string.IsNullOrWhiteSpace(seasonLabel)) throw new ArgumentException("Season label is required.", nameof(seasonLabel));
        if (updates.Count == 0) throw new ArgumentException("At least one category result is required.", nameof(updates));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in updates)
        {
            ValidateCategory(row.Category);
            if (!seen.Add(row.Category)) throw new ArgumentException($"Duplicate category: {row.Category}", nameof(updates));
            if (!IsValidPayload(row.PayloadJson, out var actualCount) || actualCount != row.ItemCount)
                throw new ArgumentException($"Invalid JSON payload or item count for {row.Category}.", nameof(updates));
            if (row.Succeeded && row.Error is not null) throw new ArgumentException("Successful categories cannot have an error.", nameof(updates));
        }
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var transaction = connection.BeginTransaction();
            foreach (var row in updates)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.Parameters.AddWithValue("$season", seasonKey);
                command.Parameters.AddWithValue("$label", seasonLabel);
                command.Parameters.AddWithValue("$category", row.Category);
                command.Parameters.AddWithValue("$payload", row.PayloadJson);
                command.Parameters.AddWithValue("$count", row.ItemCount);
                command.Parameters.AddWithValue("$attempt", attemptedAtUtc.ToUniversalTime().ToString("O"));
                command.Parameters.AddWithValue("$success", (succeededAtUtc ?? attemptedAtUtc).ToUniversalTime().ToString("O"));
                command.Parameters.AddWithValue("$partial", row.Succeeded && !row.IsPartial ? 0 : 1);
                command.Parameters.AddWithValue("$failure", (object?)row.Error ?? DBNull.Value);
                if (row.Succeeded)
                {
                    using (var remove = connection.CreateCommand())
                    {
                        remove.Transaction = transaction;
                        remove.CommandText = "DELETE FROM schedule_fixtures WHERE season_key=$season AND category=$category;";
                        remove.Parameters.AddWithValue("$season", seasonKey);
                        remove.Parameters.AddWithValue("$category", row.Category);
                        remove.ExecuteNonQuery();
                    }
                    command.CommandText = """
                        INSERT INTO schedule_snapshots(season_key,season_label,category,payload_json,item_count,is_partial,schema_version,last_attempt_utc,last_success_utc,last_failure)
                        VALUES($season,$label,$category,$payload,$count,$partial,$schema,$attempt,$success,NULL)
                        ON CONFLICT(season_key,category) DO UPDATE SET season_label=excluded.season_label,payload_json=excluded.payload_json,item_count=excluded.item_count,is_partial=0,schema_version=excluded.schema_version,last_attempt_utc=excluded.last_attempt_utc,last_success_utc=excluded.last_success_utc,last_failure=NULL;
                        """;
                    command.Parameters.AddWithValue("$schema", CurrentSchemaVersion);
                }
                else
                {
                    command.CommandText = """
                        INSERT INTO schedule_snapshots(season_key,season_label,category,payload_json,item_count,is_partial,schema_version,last_attempt_utc,last_success_utc,last_failure)
                        VALUES($season,$label,$category,'[]',0,1,$schema,$attempt,NULL,$failure)
                        ON CONFLICT(season_key,category) DO UPDATE SET season_label=excluded.season_label,is_partial=1,last_attempt_utc=excluded.last_attempt_utc,last_failure=excluded.last_failure;
                        """;
                    command.Parameters.AddWithValue("$schema", CurrentSchemaVersion);
                }
                command.ExecuteNonQuery();
                if (row.Succeeded) InsertFixtureRows(connection, transaction, seasonKey, row.Category, row.PayloadJson);
            }
            transaction.Commit();
        }, cancellationToken);
    }

    /// <summary>Imports one validated legacy JSON season without replacing data already migrated or synchronized.</summary>
    public Task ImportLegacyAsync(string seasonKey, string seasonLabel, IReadOnlyCollection<ScheduleCategoryWrite> categories,
        DateTimeOffset savedAtUtc, bool isPartial, CancellationToken cancellationToken = default)
    {
        ValidateSeasonKey(seasonKey);
        foreach (var row in categories)
        {
            ValidateCategory(row.Category);
            if (!IsValidPayload(row.PayloadJson, out var count) || count != row.ItemCount) throw new ArgumentException("Invalid legacy category payload.", nameof(categories));
        }
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var transaction = connection.BeginTransaction();
            foreach (var row in categories)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    INSERT OR IGNORE INTO schedule_snapshots(season_key,season_label,category,payload_json,item_count,is_partial,schema_version,last_attempt_utc,last_success_utc,last_failure)
                    VALUES($season,$label,$category,$payload,$count,$partial,$schema,$saved,$saved,NULL);
                    """;
                command.Parameters.AddWithValue("$season", seasonKey);
                command.Parameters.AddWithValue("$label", seasonLabel);
                command.Parameters.AddWithValue("$category", row.Category);
                command.Parameters.AddWithValue("$payload", row.PayloadJson);
                command.Parameters.AddWithValue("$count", row.ItemCount);
                command.Parameters.AddWithValue("$partial", isPartial ? 1 : 0);
                command.Parameters.AddWithValue("$schema", CurrentSchemaVersion);
                command.Parameters.AddWithValue("$saved", savedAtUtc.ToUniversalTime().ToString("O"));
                var inserted = command.ExecuteNonQuery();
                if (inserted > 0) InsertFixtureRows(connection, transaction, seasonKey, row.Category, row.PayloadJson);
            }
            transaction.Commit();
        }, cancellationToken);
    }

    public Task DeleteAllAsync(CancellationToken cancellationToken = default)
        => WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM schedule_snapshots;";
            command.ExecuteNonQuery();
            command.CommandText = "DELETE FROM schedule_fixtures;";
            command.ExecuteNonQuery();
        }, cancellationToken);

    private async Task<T> WithGateAsync<T>(Func<T> action, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await Task.Run(action, cancellationToken).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    private async Task WithGateAsync(Action action, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { await Task.Run(action, cancellationToken).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    private SqliteConnection Open()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _databasePath, Mode = SqliteOpenMode.ReadWriteCreate, Pooling = true }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000; PRAGMA journal_mode=WAL;";
        command.ExecuteNonQuery();
        return connection;
    }

    private static void EnsureSchema(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        var version = Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
        if (version > CurrentSchemaVersion) throw new InvalidDataException($"Schedule database schema {version} is newer than supported {CurrentSchemaVersion}.");
        if (version == CurrentSchemaVersion) return;
        using var transaction = connection.BeginTransaction();
        command.Transaction = transaction;
        if (version == 0)
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS schedule_snapshots (
                season_key TEXT NOT NULL,
                season_label TEXT NOT NULL,
                category TEXT NOT NULL,
                payload_json TEXT NOT NULL,
                item_count INTEGER NOT NULL CHECK(item_count >= 0),
                is_partial INTEGER NOT NULL CHECK(is_partial IN (0,1)),
                schema_version INTEGER NOT NULL,
                last_attempt_utc TEXT,
                last_success_utc TEXT,
                last_failure TEXT,
                PRIMARY KEY(season_key, category)
            );
            CREATE INDEX IF NOT EXISTS ix_schedule_snapshots_success ON schedule_snapshots(season_key, last_success_utc);
            """;
            command.ExecuteNonQuery();
        }
        if (version < 2)
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS schedule_fixtures (
                    season_key TEXT NOT NULL,
                    category TEXT NOT NULL,
                    match_key TEXT NOT NULL,
                    match_id TEXT,
                    match_date TEXT,
                    kickoff TEXT,
                    status TEXT,
                    home_score INTEGER,
                    away_score INTEGER,
                    source_url TEXT,
                    payload_json TEXT NOT NULL,
                    PRIMARY KEY(season_key, category, match_key)
                );
                CREATE INDEX IF NOT EXISTS ix_schedule_fixtures_date ON schedule_fixtures(season_key, match_date, kickoff);
                PRAGMA user_version=2;
                """;
            command.ExecuteNonQuery();
            if (version == 1)
            {
                var rows = new List<(string Season, string Category, string Payload)>();
                using (var read = connection.CreateCommand())
                {
                    read.Transaction = transaction;
                    read.CommandText = "SELECT season_key, category, payload_json FROM schedule_snapshots;";
                    using var reader = read.ExecuteReader();
                    while (reader.Read()) rows.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
                }
                foreach (var row in rows) InsertFixtureRows(connection, transaction, row.Season, row.Category, row.Payload);
                using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = "UPDATE schedule_snapshots SET schema_version=2;";
                update.ExecuteNonQuery();
            }
        }
        transaction.Commit();
    }

    private static void InsertFixtureRows(SqliteConnection connection, SqliteTransaction transaction, string seasonKey,
        string category, string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson, JsonOptions);
        foreach (var item in document.RootElement.EnumerateArray())
        {
            var matchId = GetString(item, "MatchId");
            var matchCode = GetString(item, "MatchCode");
            var date = GetString(item, "Date");
            var kickoff = GetString(item, "Kickoff");
            var home = GetString(item, "Home");
            var away = GetString(item, "Away");
            var stableId = !string.IsNullOrWhiteSpace(matchId) ? "id:" + matchId :
                !string.IsNullOrWhiteSpace(matchCode) ? "code:" + matchCode :
                string.Join("|", seasonKey, category, date, kickoff, home, away);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO schedule_fixtures(season_key,category,match_key,match_id,match_date,kickoff,status,home_score,away_score,source_url,payload_json)
                VALUES($season,$category,$key,$id,$date,$kickoff,$status,$home_score,$away_score,$source,$payload);
                """;
            command.Parameters.AddWithValue("$season", seasonKey);
            command.Parameters.AddWithValue("$category", category);
            command.Parameters.AddWithValue("$key", stableId);
            command.Parameters.AddWithValue("$id", DbValue(matchId));
            command.Parameters.AddWithValue("$date", DbValue(date));
            command.Parameters.AddWithValue("$kickoff", DbValue(kickoff));
            command.Parameters.AddWithValue("$status", DbValue(GetString(item, "Status")));
            command.Parameters.AddWithValue("$home_score", DbValue(GetInt(item, "HomeScore")));
            command.Parameters.AddWithValue("$away_score", DbValue(GetInt(item, "AwayScore")));
            command.Parameters.AddWithValue("$source", DbValue(GetString(item, "SourceUrl")));
            command.Parameters.AddWithValue("$payload", item.GetRawText());
            command.ExecuteNonQuery();
        }
    }

    private static string GetString(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.String)
                return property.Value.GetString() ?? "";
        return "";
    }

    private static object DbValue(string value) => string.IsNullOrEmpty(value) ? DBNull.Value : value;
    private static object DbValue(int? value) => value.HasValue ? value.Value : DBNull.Value;
    private static int? GetInt(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                return property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var value) ? value : null;
        return null;
    }

    private static bool IsValidPayload(string? json, out int count)
    {
        count = -1;
        if (json is null || System.Text.Encoding.UTF8.GetByteCount(json) > MaximumPayloadBytes) return false;
        try
        {
            using var document = JsonDocument.Parse(json, JsonOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Array) return false;
            count = document.RootElement.GetArrayLength();
            return count <= 20_000;
        }
        catch (JsonException) { return false; }
    }

    private static DateTimeOffset? ParseDate(string? value)
        => DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind, out var parsed) ? parsed : null;

    private static void ValidateSeasonKey(string key)
    {
        if (key is null || !Regex.IsMatch(key, "^\\d{4}$", RegexOptions.CultureInvariant))
            throw new ArgumentException("Season key must be a four-digit start year.", nameof(key));
    }

    private static void ValidateCategory(string category)
    {
        if (!Categories.Contains(category)) throw new ArgumentException($"Unknown schedule category: {category}", nameof(category));
    }
}
