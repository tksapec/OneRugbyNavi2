using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace OneRugbyNavi2.Infrastructure;

public sealed record ScheduleCategoryWrite(string Category, string PayloadJson, int ItemCount, bool Succeeded,
    string? Error = null, bool IsPartial = false);
public enum ScheduleCategoryValidationIssue
{
    CorruptPayload,
    UnsupportedDataVersion
}

public sealed record ScheduleCategorySnapshot(string Category, string PayloadJson, int ItemCount, bool IsPartial,
    DateTimeOffset? LastAttemptAtUtc, DateTimeOffset? LastSuccessAtUtc, string? LastFailure,
    ScheduleCategoryValidationIssue? ValidationIssue = null);
public sealed record ScheduleSeasonSnapshot(string SeasonKey, string SeasonLabel, IReadOnlyDictionary<string, ScheduleCategorySnapshot> Categories)
{
    public DateTimeOffset? LastSuccessAtUtc => Categories.Values.Where(row => row.LastSuccessAtUtc.HasValue)
        .Select(row => row.LastSuccessAtUtc).Max();
    public bool IsPartial => Categories.Count < 5 || Categories.Values.Any(row => row.IsPartial || row.LastSuccessAtUtc is null || row.ValidationIssue.HasValue);
    public bool HasSuccessfulEmptyCategory => Categories.Values.Any(row => row.LastSuccessAtUtc.HasValue && row.ItemCount == 0 && !row.IsPartial);
}

/// <summary>Versioned, per-season/category schedule snapshots. The repository owns only its explicit user-data database.</summary>
public sealed class ScheduleSqliteRepository
{
    private const int CurrentSchemaVersion = 4;
    private const int CurrentScheduleDataVersion = 2;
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

    /// <summary>Adds or refreshes the schedule snapshot while preserving user-entered attendance details.</summary>
    public Task<AttendancePlan> SaveAttendancePlanAsync(AttendancePlan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ValidateAttendancePlan(plan);
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var transaction = connection.BeginTransaction();
            var existing = LoadAttendancePlan(connection, transaction, plan.PlanKey);
            if (existing is not null && !string.IsNullOrWhiteSpace(existing.OfficialMatchId) &&
                !string.IsNullOrWhiteSpace(plan.OfficialMatchId) &&
                !string.Equals(existing.OfficialMatchId, plan.OfficialMatchId, StringComparison.Ordinal))
                throw new InvalidOperationException("An attendance key cannot be reused for a different official match ID.");
            if (existing is not null && string.IsNullOrWhiteSpace(existing.OfficialMatchId) &&
                string.IsNullOrWhiteSpace(plan.OfficialMatchId) && !string.IsNullOrWhiteSpace(existing.MatchCode) &&
                string.Equals(existing.MatchCode, plan.MatchCode, StringComparison.Ordinal) &&
                (!string.Equals(existing.HomeTeam, plan.HomeTeam, StringComparison.Ordinal) ||
                 !string.Equals(existing.AwayTeam, plan.AwayTeam, StringComparison.Ordinal)))
                throw new InvalidOperationException("An attendance key cannot be reused for a different provisional fixture.");

            var changed = existing is not null &&
                (!string.Equals(existing.MatchDate, plan.MatchDate, StringComparison.Ordinal) ||
                 !string.Equals(existing.Kickoff, plan.Kickoff, StringComparison.Ordinal) ||
                 !string.Equals(existing.HomeTeam, plan.HomeTeam, StringComparison.Ordinal) ||
                 !string.Equals(existing.AwayTeam, plan.AwayTeam, StringComparison.Ordinal) ||
                 !string.Equals(existing.Venue, plan.Venue, StringComparison.Ordinal));
            var saved = MergeScheduleRefresh(existing, plan, changed);

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO attendance_plans(plan_key,season_key,season_label,category,official_match_id,match_code,home_team,away_team,match_date,kickoff,venue,match_status,previous_match_date,previous_kickoff,previous_home_team,previous_away_team,previous_venue,seat,note,attended,season_ticket_used,added_at_utc,updated_at_utc,schedule_changed_at_utc)
                VALUES($key,$season,$label,$category,$id,$code,$home,$away,$date,$kickoff,$venue,$status,$prev_date,$prev_kickoff,$prev_home,$prev_away,$prev_venue,$seat,$note,$attended,$ticket,$added,$updated,$changed_at)
                ON CONFLICT(plan_key) DO UPDATE SET season_key=excluded.season_key,season_label=excluded.season_label,category=excluded.category,official_match_id=excluded.official_match_id,match_code=excluded.match_code,home_team=excluded.home_team,away_team=excluded.away_team,match_date=excluded.match_date,kickoff=excluded.kickoff,venue=excluded.venue,match_status=excluded.match_status,previous_match_date=excluded.previous_match_date,previous_kickoff=excluded.previous_kickoff,previous_home_team=excluded.previous_home_team,previous_away_team=excluded.previous_away_team,previous_venue=excluded.previous_venue,seat=excluded.seat,note=excluded.note,attended=excluded.attended,season_ticket_used=excluded.season_ticket_used,added_at_utc=excluded.added_at_utc,updated_at_utc=excluded.updated_at_utc,schedule_changed_at_utc=excluded.schedule_changed_at_utc;
                """;
            BindPlan(command, saved);
            command.ExecuteNonQuery();
            transaction.Commit();
            return saved;
        }, cancellationToken);
    }

    public Task<IReadOnlyList<AttendancePlan>> LoadAttendancePlansAsync(CancellationToken cancellationToken = default)
        => WithGateAsync<IReadOnlyList<AttendancePlan>>(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT plan_key,season_key,season_label,category,official_match_id,match_code,home_team,away_team,match_date,kickoff,venue,match_status,previous_match_date,previous_kickoff,previous_home_team,previous_away_team,previous_venue,seat,note,attended,season_ticket_used,added_at_utc,updated_at_utc,schedule_changed_at_utc FROM attendance_plans ORDER BY added_at_utc;";
            using var reader = command.ExecuteReader();
            var plans = new List<AttendancePlan>();
            while (reader.Read()) plans.Add(ReadAttendancePlan(reader));
            return plans;
        }, cancellationToken);

    public Task<bool> RefreshAttendancePlanAsync(string planKey, DateTimeOffset expectedUpdatedAtUtc,
        AttendancePlan refreshed, CancellationToken cancellationToken = default)
    {
        ValidatePlanKey(planKey);
        ArgumentNullException.ThrowIfNull(refreshed);
        ValidateAttendancePlan(refreshed);
        if (!string.Equals(planKey, refreshed.PlanKey, StringComparison.Ordinal))
            throw new ArgumentException("The refresh key must match the attendance plan key.", nameof(refreshed));
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var transaction = connection.BeginTransaction();
            var existing = LoadAttendancePlan(connection, transaction, planKey);
            if (existing is null || existing.UpdatedAtUtc.ToUniversalTime() != expectedUpdatedAtUtc.ToUniversalTime())
            {
                transaction.Rollback();
                return false;
            }
            if (!AttendancePlanFixtureMatcher.SameFixture(existing, refreshed))
            {
                transaction.Rollback();
                return false;
            }
            var changed = !string.Equals(existing.MatchDate, refreshed.MatchDate, StringComparison.Ordinal) ||
                !string.Equals(existing.Kickoff, refreshed.Kickoff, StringComparison.Ordinal) ||
                !string.Equals(existing.HomeTeam, refreshed.HomeTeam, StringComparison.Ordinal) ||
                !string.Equals(existing.AwayTeam, refreshed.AwayTeam, StringComparison.Ordinal) ||
                !string.Equals(existing.Venue, refreshed.Venue, StringComparison.Ordinal);
            var saved = MergeScheduleRefresh(existing, refreshed, changed);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "UPDATE attendance_plans SET season_key=$season,season_label=$label,category=$category,official_match_id=$id,match_code=$code,home_team=$home,away_team=$away,match_date=$date,kickoff=$kickoff,venue=$venue,match_status=$status,previous_match_date=$prev_date,previous_kickoff=$prev_kickoff,previous_home_team=$prev_home,previous_away_team=$prev_away,previous_venue=$prev_venue,updated_at_utc=$updated,schedule_changed_at_utc=$changed_at WHERE plan_key=$key AND updated_at_utc=$expected;";
            BindScheduleRefresh(command, saved);
            command.Parameters.AddWithValue("$expected", expectedUpdatedAtUtc.ToUniversalTime().ToString("O"));
            var changedRows = command.ExecuteNonQuery();
            if (changedRows != 1)
            {
                transaction.Rollback();
                return false;
            }
            transaction.Commit();
            return true;
        }, cancellationToken);
    }

    public Task UpdateAttendancePlanSeatAsync(string planKey, string? seat, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken = default)
        => UpdateAttendancePlanFieldAsync(planKey, "seat", seat, 200, updatedAtUtc, cancellationToken);

    public Task UpdateAttendancePlanDetailsAsync(string planKey, string? seat, string? note, DateTimeOffset updatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ValidatePlanKey(planKey);
        if (seat?.Length > 200) throw new ArgumentException("Seat must be 200 characters or fewer.", nameof(seat));
        if (note?.Length > 2000) throw new ArgumentException("Note must be 2,000 characters or fewer.", nameof(note));
        if (updatedAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Update timestamp must be UTC.", nameof(updatedAtUtc));
        seat = string.IsNullOrEmpty(seat) ? null : seat;
        note = string.IsNullOrEmpty(note) ? null : note;
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE attendance_plans SET seat=$seat,note=$note,updated_at_utc=$updated WHERE plan_key=$key;";
            command.Parameters.AddWithValue("$seat", (object?)seat ?? DBNull.Value);
            command.Parameters.AddWithValue("$note", (object?)note ?? DBNull.Value);
            command.Parameters.AddWithValue("$updated", updatedAtUtc.ToString("O"));
            command.Parameters.AddWithValue("$key", planKey);
            if (command.ExecuteNonQuery() != 1) throw new KeyNotFoundException("Attendance plan was not found.");
        }, cancellationToken);
    }

    public Task UpdateAttendancePlanNoteAsync(string planKey, string? note, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken = default)
        => UpdateAttendancePlanFieldAsync(planKey, "note", note, 2000, updatedAtUtc, cancellationToken);

    public Task UpdateAttendancePlanAttendedAsync(string planKey, bool attended, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken = default)
        => UpdateAttendancePlanFlagAsync(planKey, "attended", attended, updatedAtUtc, cancellationToken);

    public Task UpdateAttendancePlanSeasonTicketAsync(string planKey, bool used, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken = default)
        => UpdateAttendancePlanFlagAsync(planKey, "season_ticket_used", used, updatedAtUtc, cancellationToken);

    private Task UpdateAttendancePlanFieldAsync(string planKey, string column, string? value, int maximumLength,
        DateTimeOffset updatedAtUtc, CancellationToken cancellationToken)
    {
        ValidatePlanKey(planKey);
        if (value?.Length > maximumLength) throw new ArgumentException($"Value must be {maximumLength} characters or fewer.", nameof(value));
        if (column is not ("seat" or "note")) throw new ArgumentOutOfRangeException(nameof(column));
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = $"UPDATE attendance_plans SET {column}=$value,updated_at_utc=$updated WHERE plan_key=$key;";
            command.Parameters.AddWithValue("$value", (object?)value ?? DBNull.Value);
            command.Parameters.AddWithValue("$updated", updatedAtUtc.ToUniversalTime().ToString("O"));
            command.Parameters.AddWithValue("$key", planKey);
            if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Attendance plan was not found.");
        }, cancellationToken);
    }

    private Task UpdateAttendancePlanFlagAsync(string planKey, string column, bool value, DateTimeOffset updatedAtUtc,
        CancellationToken cancellationToken)
    {
        ValidatePlanKey(planKey);
        if (column is not ("attended" or "season_ticket_used")) throw new ArgumentOutOfRangeException(nameof(column));
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = $"UPDATE attendance_plans SET {column}=$value,updated_at_utc=$updated WHERE plan_key=$key;";
            command.Parameters.AddWithValue("$value", value ? 1 : 0);
            command.Parameters.AddWithValue("$updated", updatedAtUtc.ToUniversalTime().ToString("O"));
            command.Parameters.AddWithValue("$key", planKey);
            if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Attendance plan was not found.");
        }, cancellationToken);
    }

    public Task DeleteAttendancePlanAsync(string planKey, CancellationToken cancellationToken = default)
    {
        ValidatePlanKey(planKey);
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM attendance_plans WHERE plan_key=$key;";
            command.Parameters.AddWithValue("$key", planKey);
            command.ExecuteNonQuery();
        }, cancellationToken);
    }

    public Task<bool> DeleteAttendancePlanForFixtureAsync(AttendancePlan expected, DateTimeOffset expectedUpdatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ValidateAttendancePlan(expected);
        return WithGateAsync(() =>
        {
            using var connection = Open();
            EnsureSchema(connection);
            using var transaction = connection.BeginTransaction();
            var existing = LoadAttendancePlan(connection, transaction, expected.PlanKey);
            if (existing is null || existing.UpdatedAtUtc.ToUniversalTime() != expectedUpdatedAtUtc.ToUniversalTime() ||
                !AttendancePlanFixtureMatcher.SameFixture(existing, expected))
            {
                transaction.Rollback();
                return false;
            }
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM attendance_plans WHERE plan_key=$key AND updated_at_utc=$expected;";
            command.Parameters.AddWithValue("$key", expected.PlanKey);
            command.Parameters.AddWithValue("$expected", expectedUpdatedAtUtc.ToUniversalTime().ToString("O"));
            var deleted = command.ExecuteNonQuery() == 1;
            if (!deleted)
            {
                transaction.Rollback();
                return false;
            }
            transaction.Commit();
            return true;
        }, cancellationToken);
    }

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
                var attempt = ParseDate(reader.IsDBNull(6) ? null : reader.GetString(6));
                var success = ParseDate(reader.IsDBNull(7) ? null : reader.GetString(7));
                var failure = reader.IsDBNull(8) ? null : reader.GetString(8);
                if (reader.GetInt32(5) != CurrentScheduleDataVersion)
                {
                    categories[category] = new ScheduleCategorySnapshot(category, "[]", 0, true, attempt, success,
                        failure ?? "Unsupported schedule data version.", ScheduleCategoryValidationIssue.UnsupportedDataVersion);
                    continue;
                }
                if (!IsValidPayload(payload, out var count) || count != reader.GetInt32(3))
                {
                    categories[category] = new ScheduleCategorySnapshot(category, "[]", 0, true, attempt, success,
                        failure ?? "Stored schedule payload failed validation.", ScheduleCategoryValidationIssue.CorruptPayload);
                    continue;
                }
                categories[category] = new ScheduleCategorySnapshot(category, payload, count, reader.GetInt32(4) != 0,
                    attempt, success, failure);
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
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var row in updates)
            {
                cancellationToken.ThrowIfCancellationRequested();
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
                        ON CONFLICT(season_key,category) DO UPDATE SET season_label=excluded.season_label,payload_json=excluded.payload_json,item_count=excluded.item_count,is_partial=excluded.is_partial,schema_version=excluded.schema_version,last_attempt_utc=excluded.last_attempt_utc,last_success_utc=excluded.last_success_utc,last_failure=NULL;
                        """;
                    command.Parameters.AddWithValue("$schema", CurrentScheduleDataVersion);
                }
                else
                {
                    command.CommandText = """
                        INSERT INTO schedule_snapshots(season_key,season_label,category,payload_json,item_count,is_partial,schema_version,last_attempt_utc,last_success_utc,last_failure)
                        VALUES($season,$label,$category,'[]',0,1,$schema,$attempt,NULL,$failure)
                        ON CONFLICT(season_key,category) DO UPDATE SET season_label=excluded.season_label,is_partial=1,last_attempt_utc=excluded.last_attempt_utc,last_failure=excluded.last_failure;
                        """;
                    command.Parameters.AddWithValue("$schema", CurrentScheduleDataVersion);
                }
                command.ExecuteNonQuery();
                if (row.Succeeded) InsertFixtureRows(connection, transaction, seasonKey, row.Category, row.PayloadJson);
            }
            cancellationToken.ThrowIfCancellationRequested();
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
                command.Parameters.AddWithValue("$schema", CurrentScheduleDataVersion);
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
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM schedule_snapshots;";
            command.ExecuteNonQuery();
            command.CommandText = "DELETE FROM schedule_fixtures;";
            command.ExecuteNonQuery();
            transaction.Commit();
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
        if (version < 3)
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS attendance_plans (
                    plan_key TEXT NOT NULL PRIMARY KEY,
                    season_key TEXT NOT NULL,
                    season_label TEXT NOT NULL,
                    category TEXT NOT NULL,
                    official_match_id TEXT NOT NULL DEFAULT '',
                    match_code TEXT NOT NULL DEFAULT '',
                    home_team TEXT NOT NULL,
                    away_team TEXT NOT NULL,
                    match_date TEXT NOT NULL DEFAULT '',
                    kickoff TEXT NOT NULL DEFAULT '',
                    venue TEXT NOT NULL DEFAULT '',
                    match_status TEXT NOT NULL DEFAULT '',
                    previous_match_date TEXT,
                    previous_kickoff TEXT,
                    previous_home_team TEXT,
                    previous_away_team TEXT,
                    previous_venue TEXT,
                    seat TEXT,
                    note TEXT,
                    attended INTEGER NOT NULL DEFAULT 0 CHECK(attended IN (0,1)),
                    season_ticket_used INTEGER NOT NULL DEFAULT 0 CHECK(season_ticket_used IN (0,1)),
                    added_at_utc TEXT NOT NULL,
                    updated_at_utc TEXT NOT NULL,
                    schedule_changed_at_utc TEXT
                );
                CREATE INDEX IF NOT EXISTS ix_attendance_plans_start ON attendance_plans(season_key, match_date, kickoff);
                PRAGMA user_version=3;
                """;
            command.ExecuteNonQuery();
        }
        if (version < 4)
        {
            var rows = new List<(string OldKey, string NewKey, string TemporaryKey)>();
            using (var read = connection.CreateCommand())
            {
                read.Transaction = transaction;
                read.CommandText = "SELECT plan_key,season_key,category,official_match_id,match_code,match_date,kickoff,home_team,away_team FROM attendance_plans;";
                using var reader = read.ExecuteReader();
                while (reader.Read())
                {
                    rows.Add((reader.GetString(0), AttendancePlanIdentity.Create(reader.GetString(1), reader.GetString(2),
                        reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
                        reader.GetString(7), reader.GetString(8)), "__batch06_migration__" + Guid.NewGuid().ToString("N")));
                }
            }
            foreach (var row in rows)
            {
                using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = "UPDATE attendance_plans SET plan_key=$temporary WHERE plan_key=$old;";
                update.Parameters.AddWithValue("$temporary", row.TemporaryKey);
                update.Parameters.AddWithValue("$old", row.OldKey);
                update.ExecuteNonQuery();
            }
            foreach (var row in rows)
            {
                using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = "UPDATE attendance_plans SET plan_key=$new WHERE plan_key=$temporary;";
                update.Parameters.AddWithValue("$new", row.NewKey);
                update.Parameters.AddWithValue("$temporary", row.TemporaryKey);
                update.ExecuteNonQuery();
            }
            command.CommandText = "PRAGMA user_version=4;";
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static AttendancePlan? LoadAttendancePlan(SqliteConnection connection, SqliteTransaction transaction, string key)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT plan_key,season_key,season_label,category,official_match_id,match_code,home_team,away_team,match_date,kickoff,venue,match_status,previous_match_date,previous_kickoff,previous_home_team,previous_away_team,previous_venue,seat,note,attended,season_ticket_used,added_at_utc,updated_at_utc,schedule_changed_at_utc FROM attendance_plans WHERE plan_key=$key;";
        command.Parameters.AddWithValue("$key", key);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadAttendancePlan(reader) : null;
    }

    private static AttendancePlan MergeScheduleRefresh(AttendancePlan? existing, AttendancePlan incoming, bool changed)
        => existing is null
            ? incoming with { AddedAtUtc = incoming.AddedAtUtc.ToUniversalTime(), UpdatedAtUtc = incoming.UpdatedAtUtc.ToUniversalTime() }
            : incoming with
            {
                Seat = existing.Seat,
                Note = existing.Note,
                Attended = existing.Attended,
                SeasonTicketUsed = existing.SeasonTicketUsed,
                AddedAtUtc = existing.AddedAtUtc,
                UpdatedAtUtc = incoming.UpdatedAtUtc.ToUniversalTime(),
                PreviousMatchDate = changed ? existing.MatchDate : existing.PreviousMatchDate,
                PreviousKickoff = changed ? existing.Kickoff : existing.PreviousKickoff,
                PreviousHomeTeam = changed ? existing.HomeTeam : existing.PreviousHomeTeam,
                PreviousAwayTeam = changed ? existing.AwayTeam : existing.PreviousAwayTeam,
                PreviousVenue = changed ? existing.Venue : existing.PreviousVenue,
                ScheduleChangedAtUtc = changed ? incoming.UpdatedAtUtc.ToUniversalTime() : existing.ScheduleChangedAtUtc
            };

    private static void BindScheduleRefresh(SqliteCommand command, AttendancePlan plan)
    {
        command.Parameters.AddWithValue("$key", plan.PlanKey);
        command.Parameters.AddWithValue("$season", plan.SeasonKey);
        command.Parameters.AddWithValue("$label", plan.SeasonLabel);
        command.Parameters.AddWithValue("$category", plan.CategoryCode);
        command.Parameters.AddWithValue("$id", plan.OfficialMatchId);
        command.Parameters.AddWithValue("$code", plan.MatchCode);
        command.Parameters.AddWithValue("$home", plan.HomeTeam);
        command.Parameters.AddWithValue("$away", plan.AwayTeam);
        command.Parameters.AddWithValue("$date", plan.MatchDate);
        command.Parameters.AddWithValue("$kickoff", plan.Kickoff);
        command.Parameters.AddWithValue("$venue", plan.Venue);
        command.Parameters.AddWithValue("$status", plan.MatchStatus);
        command.Parameters.AddWithValue("$prev_date", (object?)plan.PreviousMatchDate ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_kickoff", (object?)plan.PreviousKickoff ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_home", (object?)plan.PreviousHomeTeam ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_away", (object?)plan.PreviousAwayTeam ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_venue", (object?)plan.PreviousVenue ?? DBNull.Value);
        command.Parameters.AddWithValue("$updated", plan.UpdatedAtUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$changed_at", plan.ScheduleChangedAtUtc?.ToUniversalTime().ToString("O") is { } changed ? changed : DBNull.Value);
    }

    private static AttendancePlan ReadAttendancePlan(SqliteDataReader reader)
        => new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5),
            reader.GetString(6), reader.GetString(7), reader.GetString(8), reader.GetString(9), reader.GetString(10), reader.GetString(11),
            ReadNullable(reader, 12), ReadNullable(reader, 13), ReadNullable(reader, 14), ReadNullable(reader, 15), ReadNullable(reader, 16),
            ReadNullable(reader, 17), ReadNullable(reader, 18), reader.GetInt32(19) != 0, reader.GetInt32(20) != 0,
            ParseDate(reader.GetString(21)) ?? DateTimeOffset.MinValue, ParseDate(reader.GetString(22)) ?? DateTimeOffset.MinValue,
            ParseDate(ReadNullable(reader, 23)));

    private static string? ReadNullable(SqliteDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static void BindPlan(SqliteCommand command, AttendancePlan plan)
    {
        command.Parameters.AddWithValue("$key", plan.PlanKey);
        command.Parameters.AddWithValue("$season", plan.SeasonKey);
        command.Parameters.AddWithValue("$label", plan.SeasonLabel);
        command.Parameters.AddWithValue("$category", plan.CategoryCode);
        command.Parameters.AddWithValue("$id", plan.OfficialMatchId);
        command.Parameters.AddWithValue("$code", plan.MatchCode);
        command.Parameters.AddWithValue("$home", plan.HomeTeam);
        command.Parameters.AddWithValue("$away", plan.AwayTeam);
        command.Parameters.AddWithValue("$date", plan.MatchDate);
        command.Parameters.AddWithValue("$kickoff", plan.Kickoff);
        command.Parameters.AddWithValue("$venue", plan.Venue);
        command.Parameters.AddWithValue("$status", plan.MatchStatus);
        command.Parameters.AddWithValue("$prev_date", (object?)plan.PreviousMatchDate ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_kickoff", (object?)plan.PreviousKickoff ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_home", (object?)plan.PreviousHomeTeam ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_away", (object?)plan.PreviousAwayTeam ?? DBNull.Value);
        command.Parameters.AddWithValue("$prev_venue", (object?)plan.PreviousVenue ?? DBNull.Value);
        command.Parameters.AddWithValue("$seat", (object?)plan.Seat ?? DBNull.Value);
        command.Parameters.AddWithValue("$note", (object?)plan.Note ?? DBNull.Value);
        command.Parameters.AddWithValue("$attended", plan.Attended ? 1 : 0);
        command.Parameters.AddWithValue("$ticket", plan.SeasonTicketUsed ? 1 : 0);
        command.Parameters.AddWithValue("$added", plan.AddedAtUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$updated", plan.UpdatedAtUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$changed_at", plan.ScheduleChangedAtUtc?.ToUniversalTime().ToString("O") is { } changed ? changed : DBNull.Value);
    }

    private static void ValidateAttendancePlan(AttendancePlan plan)
    {
        ValidatePlanKey(plan.PlanKey);
        ValidateSeasonKey(plan.SeasonKey);
        if (string.IsNullOrWhiteSpace(plan.SeasonLabel) || string.IsNullOrWhiteSpace(plan.CategoryCode) ||
            string.IsNullOrWhiteSpace(plan.HomeTeam) || string.IsNullOrWhiteSpace(plan.AwayTeam))
            throw new ArgumentException("Season label, category and both teams are required.", nameof(plan));
        if (plan.SeasonLabel.Length > 100 || plan.CategoryCode.Length > 64 || plan.OfficialMatchId.Length > 512 || plan.MatchCode.Length > 128 ||
            plan.HomeTeam.Length > 200 || plan.AwayTeam.Length > 200 || plan.MatchDate.Length > 100 || plan.Kickoff.Length > 32 ||
            plan.Venue.Length > 500 || plan.MatchStatus.Length > 200 || plan.Seat?.Length > 200 || plan.Note?.Length > 2000)
            throw new ArgumentException("Attendance plan fields exceed their size limits.", nameof(plan));
    }

    private static void ValidatePlanKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 1400) throw new ArgumentException("Attendance plan key is invalid.", nameof(key));
    }

    private static void InsertFixtureRows(SqliteConnection connection, SqliteTransaction transaction, string seasonKey,
        string category, string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson, JsonOptions);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO schedule_fixtures(season_key,category,match_key,match_id,match_date,kickoff,status,home_score,away_score,source_url,payload_json)
            VALUES($season,$category,$key,$id,$date,$kickoff,$status,$home_score,$away_score,$source,$payload);
            """;
        foreach (var name in new[] { "$season", "$category", "$key", "$id", "$date", "$kickoff", "$status", "$home_score", "$away_score", "$source", "$payload" })
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            command.Parameters.Add(parameter);
        }
        command.Parameters["$season"].Value = seasonKey;
        command.Parameters["$category"].Value = category;
        var rows = document.RootElement.EnumerateArray().Select(item =>
        {
            var matchId = GetString(item, "MatchId");
            var matchCode = GetString(item, "MatchCode");
            var date = GetString(item, "Date");
            var kickoff = GetString(item, "Kickoff");
            var home = GetString(item, "Home");
            var away = GetString(item, "Away");
            var key = !string.IsNullOrWhiteSpace(matchId) ? "id:" + matchId :
                !string.IsNullOrWhiteSpace(matchCode) ? "code:" + matchCode :
                CreateFallbackFixtureStorageKey(seasonKey, category, date, kickoff, home, away);
            return (Item: item, BaseKey: key);
        }).ToArray();
        var reservedBaseKeys = rows.Select(row => row.BaseKey).ToHashSet(StringComparer.Ordinal);
        var usedKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var item = row.Item;
            var matchId = GetString(item, "MatchId");
            var date = GetString(item, "Date");
            var kickoff = GetString(item, "Kickoff");
            var storageKey = row.BaseKey;
            if (usedKeys.Contains(storageKey))
            {
                var suffix = 1;
                do { storageKey = $"{row.BaseKey}#duplicate:{suffix++}"; }
                while (reservedBaseKeys.Contains(storageKey) || usedKeys.Contains(storageKey));
            }
            usedKeys.Add(storageKey);
            command.Parameters["$key"].Value = storageKey;
            command.Parameters["$id"].Value = DbValue(matchId);
            command.Parameters["$date"].Value = DbValue(date);
            command.Parameters["$kickoff"].Value = DbValue(kickoff);
            command.Parameters["$status"].Value = DbValue(GetString(item, "Status"));
            command.Parameters["$home_score"].Value = DbValue(GetInt(item, "HomeScore"));
            command.Parameters["$away_score"].Value = DbValue(GetInt(item, "AwayScore"));
            command.Parameters["$source"].Value = DbValue(GetString(item, "SourceUrl"));
            command.Parameters["$payload"].Value = item.GetRawText();
            command.ExecuteNonQuery();
        }
    }

    private static string CreateFallbackFixtureStorageKey(string seasonKey, string category, string date,
        string kickoff, string home, string away)
    {
        // Length-prefix fields so delimiters in source values cannot collapse distinct fixtures.
        var fields = new[] { seasonKey, category, date, kickoff, home, away };
        return "fallback:" + string.Concat(fields.Select(field => $"{field.Length}:{field}"));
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
