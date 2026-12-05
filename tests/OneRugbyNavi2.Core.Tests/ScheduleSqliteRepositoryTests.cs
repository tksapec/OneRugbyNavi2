using System.Text.Json;
using OneRugbyNavi2.Infrastructure;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class ScheduleSqliteRepositoryTests
{
    [Fact]
    public async Task Failed_category_keeps_previous_rows_and_last_success_while_other_category_updates()
    {
        var repository = CreateRepository();
        var first = DateTimeOffset.Parse("2026-12-01T10:00:00Z");
        await repository.CommitFetchAsync("2026", "2026-27シーズン", [Write("D1", [Match("old")]), Write("D2", [Match("d2-old")])], first);
        var attempted = first.AddHours(1);
        await repository.CommitFetchAsync("2026", "2026-27シーズン",
            [new ScheduleCategoryWrite("D1", "[]", 0, false, "network timeout"), Write("D2", [Match("d2-new")])], attempted);

        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.NotNull(snapshot);
        Assert.Equal("old", ReadMatch(snapshot.Categories["D1"].PayloadJson));
        Assert.Equal(first, snapshot.Categories["D1"].LastSuccessAtUtc);
        Assert.Equal("network timeout", snapshot.Categories["D1"].LastFailure);
        Assert.True(snapshot.Categories["D1"].IsPartial);
        Assert.Equal("d2-new", ReadMatch(snapshot.Categories["D2"].PayloadJson));
        Assert.Equal(attempted, snapshot.Categories["D2"].LastSuccessAtUtc);
    }

    [Fact]
    public async Task Malformed_snapshot_count_is_classified_without_erasing_snapshot_or_attendance_data()
    {
        var repository = CreateRepository();
        var savedAt = DateTimeOffset.Parse("2026-12-01T10:00:00Z");
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [Match("preserved")])], savedAt);
        var attendance = Plan("malformed-count-plan", "official-preserved") with { Seat = "Block A", Note = "keep this note" };
        await repository.SaveAttendancePlanAsync(attendance);
        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE schedule_snapshots SET item_count='not-a-count' WHERE season_key='2026' AND category='D1'";
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
        }

        var corrupted = await repository.LoadSeasonAsync("2026");

        Assert.NotNull(corrupted);
        var invalidCategory = corrupted.Categories["D1"];
        Assert.Equal(ScheduleCategoryValidationIssue.CorruptPayload, invalidCategory.ValidationIssue);
        Assert.True(invalidCategory.IsPartial);
        Assert.Equal(savedAt, invalidCategory.LastSuccessAtUtc);
        Assert.Equal("[]", invalidCategory.PayloadJson);
        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT payload_json, typeof(item_count) FROM schedule_snapshots WHERE season_key='2026' AND category='D1'";
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Contains("preserved", reader.GetString(0), StringComparison.Ordinal);
            Assert.Equal("text", reader.GetString(1));
        }

        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [Match("recovered")])], savedAt.AddHours(1));

        var recovered = await repository.LoadSeasonAsync("2026");
        Assert.Equal("recovered", ReadMatch(recovered!.Categories["D1"].PayloadJson));
        var preservedPlan = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("official-preserved", preservedPlan.OfficialMatchId);
        Assert.Equal("Block A", preservedPlan.Seat);
        Assert.Equal("keep this note", preservedPlan.Note);
    }

    [Fact]
    public async Task Successful_partial_refresh_remains_marked_partial()
    {
        var repository = CreateRepository();
        var first = DateTimeOffset.Parse("2026-12-01T10:00:00Z");
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [Match("old")])], first);

        var attempted = first.AddHours(1);
        await repository.CommitFetchAsync("2026", "2026-27", [
            new ScheduleCategoryWrite("D1", JsonSerializer.Serialize(new[] { Match("partial") }), 1, true, IsPartial: true)
        ], attempted);

        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.NotNull(snapshot);
        Assert.True(snapshot.Categories["D1"].IsPartial);
        Assert.Equal("partial", ReadMatch(snapshot.Categories["D1"].PayloadJson));
    }

    [Fact]
    public async Task Successful_empty_category_is_distinct_from_missing_data()
    {
        var repository = CreateRepository();
        Assert.Null(await repository.LoadSeasonAsync("2026"));
        var time = DateTimeOffset.UtcNow;
        await repository.CommitFetchAsync("2026", "2026-27シーズン", [Write("D1", [])], time);
        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.NotNull(snapshot);
        Assert.True(snapshot.HasSuccessfulEmptyCategory);
        Assert.Equal(0, snapshot.Categories["D1"].ItemCount);
        Assert.Equal(time, snapshot.Categories["D1"].LastSuccessAtUtc);
    }

    [Fact]
    public async Task Fixture_columns_keep_match_identity_dates_status_scores_and_source()
    {
        var repository = CreateRepository();
        var item = new { MatchId = "official-1", MatchCode = "M-1", Date = "12月2日", Kickoff = "14:30", Status = "試合終了",
            HomeScore = (int?)24, AwayScore = (int?)19, SourceUrl = "https://example.test/schedule", Home = "A", Away = "B" };
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [item])], DateTimeOffset.UtcNow);
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = repository.DatabasePath }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT match_id, match_date, kickoff, status, home_score, away_score, source_url FROM schedule_fixtures WHERE season_key='2026' AND category='D1';";
        using var reader = command.ExecuteReader();
        Assert.True(reader.Read());
        Assert.Equal("official-1", reader.GetString(0));
        Assert.Equal("12月2日", reader.GetString(1));
        Assert.Equal("14:30", reader.GetString(2));
        Assert.Equal("試合終了", reader.GetString(3));
        Assert.Equal(24, reader.GetInt32(4));
        Assert.Equal(19, reader.GetInt32(5));
        Assert.Equal("https://example.test/schedule", reader.GetString(6));
    }

    [Fact]
    public async Task Fixture_insert_failure_rolls_back_snapshot_and_preserves_previous_data()
    {
        var repository = CreateRepository();
        var savedAt = DateTimeOffset.UtcNow;
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [Match("old")]), Write("D2", [Match("d2-old")])], savedAt);
        var attendance = Plan("rollback-plan", "official-rollback") with { Seat = "Section B", Note = "preserve" };
        await repository.SaveAttendancePlanAsync(attendance);
        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "CREATE TRIGGER fail_selected_fixture BEFORE INSERT ON schedule_fixtures WHEN NEW.match_id='fail' BEGIN SELECT RAISE(ABORT, 'injected storage failure'); END;";
            await command.ExecuteNonQueryAsync();
        }
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => repository.CommitFetchAsync("2026", "2026-27",
            [Write("D1", [Match("fail")]), Write("D2", [Match("d2-new")])], DateTimeOffset.UtcNow.AddMinutes(1)));
        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.Equal("old", ReadMatch(snapshot!.Categories["D1"].PayloadJson));
        Assert.Equal("d2-old", ReadMatch(snapshot.Categories["D2"].PayloadJson));
        Assert.Equal(savedAt, snapshot.LastSuccessAtUtc);
        var savedPlan = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("Section B", savedPlan.Seat);
        Assert.Equal("preserve", savedPlan.Note);
    }

    [Fact]
    public async Task Delete_all_rolls_back_both_schedule_tables_when_fixture_delete_fails_and_keeps_attendance()
    {
        var repository = CreateRepository();
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [Match("preserved")])], DateTimeOffset.UtcNow);
        var plan = Plan("delete-probe", "official-probe") with { Seat = "Section A", Note = "private" };
        await repository.SaveAttendancePlanAsync(plan);
        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "CREATE TRIGGER fail_fixture_delete BEFORE DELETE ON schedule_fixtures BEGIN SELECT RAISE(ABORT, 'injected fixture delete failure'); END;";
            await command.ExecuteNonQueryAsync();
        }

        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => repository.DeleteAllAsync());

        Assert.Equal("preserved", ReadMatch((await repository.LoadSeasonAsync("2026"))!.Categories["D1"].PayloadJson));
        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM schedule_fixtures WHERE season_key='2026'";
            Assert.Equal(1L, await command.ExecuteScalarAsync());
        }
        var savedPlan = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("Section A", savedPlan.Seat);
        Assert.Equal("private", savedPlan.Note);
    }

    [Fact]
    public async Task Fixture_storage_keys_keep_duplicate_and_delimiter_bearing_rows_without_changing_semantic_ids()
    {
        var repository = CreateRepository();
        var rows = new object[]
        {
            new { matchId = "same", matchCode = "C1", date = "12|月2日", kickoff = "14:00", home = "A", away = "B", homeScore = 10, awayScore = 7 },
            new { matchId = "same", matchCode = "C1", date = "12|月2日", kickoff = "14:00", home = "A", away = "B", homeScore = 12, awayScore = 7 },
            new { matchId = "same", matchCode = "C1", date = "12|月2日", kickoff = "14:00", home = "A", away = "B", homeScore = 10, awayScore = 7 },
            new { matchId = "same#duplicate:1", matchCode = "C2", date = "12月2日", kickoff = "14:00", home = "A", away = "B" },
            new { matchId = "", matchCode = "", date = "x|y", kickoff = "z", home = "h", away = "a|b" },
            new { matchId = "", matchCode = "", date = "x", kickoff = "y|z", home = "h|a", away = "b" }
        };

        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", rows)], DateTimeOffset.UtcNow);

        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT match_key, match_id, payload_json FROM schedule_fixtures WHERE season_key='2026' AND category='D1' ORDER BY rowid";
        await using var reader = await command.ExecuteReaderAsync();
        var keys = new List<string>();
        var payloads = new List<string>();
        while (await reader.ReadAsync())
        {
            keys.Add(reader.GetString(0));
            payloads.Add(reader.GetString(2));
        }

        Assert.Equal(rows.Length, keys.Count);
        Assert.Equal(keys.Count, keys.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("id:same", keys);
        Assert.Contains("id:same#duplicate:2", keys);
        Assert.Contains("id:same#duplicate:1", keys); // Reserved for the later row's real semantic base key.
        Assert.Equal("12", JsonDocument.Parse(payloads[1]).RootElement.GetProperty("homeScore").GetInt32().ToString());
        Assert.Equal(2, keys.Count(key => key.StartsWith("fallback:", StringComparison.Ordinal)));
        Assert.Equal(new[] { 10, 10, 12 }, payloads.Take(3)
            .Select(json => JsonDocument.Parse(json).RootElement.GetProperty("homeScore").GetInt32()).Order().ToArray());
    }

    [Fact]
    public async Task Annual_parser_merge_and_sqlite_keep_ambiguous_idless_rows_and_other_categories()
    {
        var html = "<table><tr><th>ホストチーム</th><th>ビジターチーム</th><th>キックオフ</th><th>開催会場</th></tr>" +
                   "<tr><td>第1節</td><td>12月2日</td><td>14:00</td><td>Home RFC vs Away RFC</td><td>東京</td></tr>" +
                   "<tr><td>第1節</td><td>12月2日</td><td>14:00</td><td>Home RFC vs Away RFC</td><td>東京</td></tr>" +
                   "<tr><td>第1節</td><td>12月2日</td><td>14:00</td><td>Home RFC vs Away RFC</td><td>東京</td></tr></table>";
        var parsed = ScheduleTableParser.Parse(html, "2026", "D1", "https://example.test/annual");
        var merged = ScheduleFetcher.MergeRegularSeason(parsed, []);
        var repository = CreateRepository();

        Assert.Equal(3, merged.Count);
        Assert.All(merged, item => Assert.True(string.IsNullOrWhiteSpace(item.MatchId) && string.IsNullOrWhiteSpace(item.MatchCode)));
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", merged.Cast<object>().ToArray()), Write("D2", [Match("other-category")])], DateTimeOffset.UtcNow);

        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*), COUNT(DISTINCT match_key) FROM schedule_fixtures WHERE season_key='2026' AND category='D1'";
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(3, reader.GetInt32(0));
        Assert.Equal(3, reader.GetInt32(1));
        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.Equal("other-category", ReadMatch(snapshot!.Categories["D2"].PayloadJson));
    }

    [Fact]
    public async Task Reused_provisional_attendance_key_cannot_overwrite_a_different_fixture()
    {
        var repository = CreateRepository();
        var key = AttendancePlanIdentity.Create("2026", "D1", "", "round-2", "12月2日", "14:00", "Home A", "Away A");
        var original = Plan(key, matchCode: "round-2") with { HomeTeam = "Home A", AwayTeam = "Away A", Seat = "Block A", Note = "private" };
        await repository.SaveAttendancePlanAsync(original);

        var differentFixture = original with { HomeTeam = "Home B", AwayTeam = "Away B", Note = null, Seat = null };
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.SaveAttendancePlanAsync(differentFixture));

        var saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("Home A", saved.HomeTeam);
        Assert.Equal("Away A", saved.AwayTeam);
        Assert.Equal("Block A", saved.Seat);
        Assert.Equal("private", saved.Note);
    }

    [Fact]
    public async Task Schema_v1_database_migrates_snapshots_and_indexes_fixture_columns()
    {
        var path = Path.Combine(Path.GetTempPath(), "OneRugbyNavi2-schedule-tests", Guid.NewGuid().ToString("N"), "schedule.db");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE schedule_snapshots(season_key TEXT NOT NULL, season_label TEXT NOT NULL, category TEXT NOT NULL,
                    payload_json TEXT NOT NULL, item_count INTEGER NOT NULL, is_partial INTEGER NOT NULL, schema_version INTEGER NOT NULL,
                    last_attempt_utc TEXT, last_success_utc TEXT, last_failure TEXT, PRIMARY KEY(season_key,category));
                INSERT INTO schedule_snapshots VALUES('2026','2026-27','D1','[{"matchId":"old-id","home":"A","away":"B","date":"12月2日"}]',1,0,1,'2026-12-01T00:00:00.0000000+00:00','2026-12-01T00:00:00.0000000+00:00',NULL);
                PRAGMA user_version=1;
                """;
            command.ExecuteNonQuery();
        }
        var repository = new ScheduleSqliteRepository(path);
        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.Equal("old-id", ReadMatch(snapshot!.Categories["D1"].PayloadJson));
        using var verify = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString());
        verify.Open();
        using var query = verify.CreateCommand();
        query.CommandText = "SELECT match_id FROM schedule_fixtures WHERE season_key='2026';";
        Assert.Equal("old-id", query.ExecuteScalar());
    }

    [Fact]
    public async Task Schema_v2_migration_preserves_schedule_rows_and_adds_attendance_storage()
    {
        var path = Path.Combine(Path.GetTempPath(), "OneRugbyNavi2-schedule-tests", Guid.NewGuid().ToString("N"), "schedule.db");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE schedule_snapshots(season_key TEXT NOT NULL, season_label TEXT NOT NULL, category TEXT NOT NULL,
                    payload_json TEXT NOT NULL, item_count INTEGER NOT NULL, is_partial INTEGER NOT NULL, schema_version INTEGER NOT NULL,
                    last_attempt_utc TEXT, last_success_utc TEXT, last_failure TEXT, PRIMARY KEY(season_key,category));
                CREATE TABLE schedule_fixtures(season_key TEXT NOT NULL, category TEXT NOT NULL, match_key TEXT NOT NULL, match_id TEXT,
                    match_date TEXT, kickoff TEXT, status TEXT, home_score INTEGER, away_score INTEGER, source_url TEXT, payload_json TEXT NOT NULL,
                    PRIMARY KEY(season_key,category,match_key));
                INSERT INTO schedule_snapshots VALUES('2026','2026-27','D1','[{"matchId":"kept","home":"A","away":"B"}]',1,0,2,NULL,'2026-12-01T00:00:00.0000000+00:00',NULL);
                INSERT INTO schedule_fixtures VALUES('2026','D1','id:kept','kept','12月2日','14:00','',NULL,NULL,NULL,'{"matchId":"kept","home":"A","away":"B"}');
                PRAGMA user_version=2;
                """;
            command.ExecuteNonQuery();
        }

        var repository = new ScheduleSqliteRepository(path);
        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.Equal("kept", ReadMatch(snapshot!.Categories["D1"].PayloadJson));
        var plan = Plan("id:kept", officialId: "kept");
        await repository.SaveAttendancePlanAsync(plan);
        Assert.Single(await repository.LoadAttendancePlansAsync());
        using var verify = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString());
        verify.Open();
        using var query = verify.CreateCommand();
        query.CommandText = "SELECT match_id FROM schedule_fixtures WHERE season_key='2026';";
        Assert.Equal("kept", query.ExecuteScalar());
        query.CommandText = "PRAGMA user_version;";
        Assert.Equal(4L, query.ExecuteScalar());
    }

    [Fact]
    public async Task Legacy_import_is_idempotent_and_never_overwrites_sqlite_rows()
    {
        var repository = CreateRepository();
        var time = DateTimeOffset.UtcNow;
        await repository.ImportLegacyAsync("2026", "Old label", [Write("D1", [Match("legacy")])], time, false);
        await repository.CommitFetchAsync("2026", "New label", [Write("D1", [Match("new")])], time.AddHours(1));
        await repository.ImportLegacyAsync("2026", "Old label", [Write("D1", [Match("legacy")])], time, false);
        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.Equal("new", ReadMatch(snapshot!.Categories["D1"].PayloadJson));
        Assert.Equal("New label", snapshot.SeasonLabel);
    }

    [Fact]
    public async Task Delete_only_removes_schedule_records()
    {
        var repository = CreateRepository();
        await repository.CommitFetchAsync("2026", "Season", [Write("D1", [Match("x")])], DateTimeOffset.UtcNow);
        var key = AttendancePlanIdentity.Create("2026", "D1", "official-1", "M-1", "12月2日", "14:00", "A", "B");
        var plan = Plan(key, officialId: "official-1");
        await repository.SaveAttendancePlanAsync(plan);
        await repository.DeleteAllAsync();
        Assert.Null(await repository.LoadSeasonAsync("2026"));
        Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.True(File.Exists(repository.DatabasePath));
    }

    [Fact]
    public async Task Attendance_plan_preserves_private_details_when_schedule_changes_and_can_be_removed()
    {
        var repository = CreateRepository();
        var created = Plan(AttendancePlanIdentity.Create("2026", "D1", "official-1", "M-1", "12月2日", "14:00", "A", "B"), officialId: "official-1");
        await repository.SaveAttendancePlanAsync(created);
        await Task.WhenAll(
            repository.UpdateAttendancePlanSeatAsync(created.PlanKey, "バックスタンド", created.UpdatedAtUtc.AddMinutes(1)),
            repository.UpdateAttendancePlanNoteAsync(created.PlanKey, "家族と観戦", created.UpdatedAtUtc.AddMinutes(1)),
            repository.UpdateAttendancePlanAttendedAsync(created.PlanKey, true, created.UpdatedAtUtc.AddMinutes(1)),
            repository.UpdateAttendancePlanSeasonTicketAsync(created.PlanKey, true, created.UpdatedAtUtc.AddMinutes(1)));
        await repository.SaveAttendancePlanAsync(created with { MatchDate = "12月10日", Kickoff = "15:00" });

        var saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("12月10日", saved.MatchDate);
        Assert.Equal("12月2日", saved.PreviousMatchDate);
        Assert.Equal("14:00", saved.PreviousKickoff);
        Assert.Equal("バックスタンド", saved.Seat);
        Assert.Equal("家族と観戦", saved.Note);
        Assert.True(saved.Attended);
        Assert.True(saved.SeasonTicketUsed);

        await repository.DeleteAttendancePlanAsync(created.PlanKey);
        Assert.Empty(await repository.LoadAttendancePlansAsync());
    }

    [Fact]
    public async Task Attendance_plan_details_update_is_atomic_validated_and_preserves_other_fields()
    {
        var repository = CreateRepository();
        var created = Plan(AttendancePlanIdentity.Create("2026", "D1", "official-atomic", "M-1", "12月2日", "14:00", "A", "B"), officialId: "official-atomic");
        await repository.SaveAttendancePlanAsync(created);
        await repository.UpdateAttendancePlanAttendedAsync(created.PlanKey, true, DateTimeOffset.UtcNow);
        await repository.UpdateAttendancePlanSeasonTicketAsync(created.PlanKey, true, DateTimeOffset.UtcNow);
        var updatedAt = DateTimeOffset.UtcNow;

        await repository.UpdateAttendancePlanDetailsAsync(created.PlanKey, "指定席", "家族と観戦", updatedAt);
        var saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("指定席", saved.Seat);
        Assert.Equal("家族と観戦", saved.Note);
        Assert.True(saved.Attended);
        Assert.True(saved.SeasonTicketUsed);
        Assert.Equal(created.AddedAtUtc, saved.AddedAtUtc);
        Assert.Equal(created.MatchDate, saved.MatchDate);
        Assert.Equal(created.OfficialMatchId, saved.OfficialMatchId);

        await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={repository.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "CREATE TRIGGER reject_plan_details BEFORE UPDATE OF seat,note ON attendance_plans BEGIN SELECT RAISE(ABORT,'simulated write failure'); END;";
            await command.ExecuteNonQueryAsync();
        }
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => repository.UpdateAttendancePlanDetailsAsync(created.PlanKey, "別席", "別メモ", DateTimeOffset.UtcNow));
        saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("指定席", saved.Seat);
        Assert.Equal("家族と観戦", saved.Note);

        await Assert.ThrowsAsync<ArgumentException>(() => repository.UpdateAttendancePlanDetailsAsync(created.PlanKey, "x", new string('n', 2001), DateTimeOffset.UtcNow));
        await Assert.ThrowsAsync<ArgumentException>(() => repository.UpdateAttendancePlanDetailsAsync(created.PlanKey, "x", "y", DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(1))));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => repository.UpdateAttendancePlanDetailsAsync("missing-key", null, null, DateTimeOffset.UtcNow));
        saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("指定席", saved.Seat);
        Assert.Equal("家族と観戦", saved.Note);
    }

    [Fact]
    public async Task Cancelled_old_schedule_write_cannot_replace_a_newer_committed_snapshot()
    {
        var repository = CreateRepository();
        var current = DateTimeOffset.UtcNow;
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [Match("new-generation")])], current, current);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.CommitFetchAsync(
            "2026", "2026-27", [Write("D1", [Match("stale-generation")])], current.AddMinutes(-1), current.AddMinutes(-1), cancelled.Token));

        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.Equal("new-generation", ReadMatch(snapshot!.Categories["D1"].PayloadJson));
        Assert.Equal(current, snapshot.Categories["D1"].LastSuccessAtUtc);
    }

    [Fact]
    public async Task Different_official_match_ids_never_merge_and_missing_ids_use_existing_schedule_key()
    {
        var repository = CreateRepository();
        await repository.SaveAttendancePlanAsync(Plan(AttendancePlanIdentity.Create("2026", "D1", "id-a", "M-1", "12月2日", "14:00", "A", "B"), officialId: "id-a"));
        await repository.SaveAttendancePlanAsync(Plan(AttendancePlanIdentity.Create("2026", "D1", "id-b", "M-1", "12月2日", "14:00", "A", "B"), officialId: "id-b"));
        var provisionalKey = AttendancePlanIdentity.Create("2026", "D1", "", "M-2", "12月3日", "15:00", "C", "D");
        await repository.SaveAttendancePlanAsync(Plan(provisionalKey, matchCode: "M-2"));

        var plans = await repository.LoadAttendancePlansAsync();
        Assert.Equal(3, plans.Count);
        Assert.Contains(plans, row => row.PlanKey == "id:2026:D1:id-a");
        Assert.Contains(plans, row => row.PlanKey == "id:2026:D1:id-b");
        Assert.Equal("code:2026:D1:M-2", provisionalKey);
    }

    [Fact]
    public async Task V3_attendance_key_migration_preserves_private_details_and_scopes_identity()
    {
        var path = Path.Combine(Path.GetTempPath(), "OneRugbyNavi2-schedule-tests", Guid.NewGuid().ToString("N"), "schedule.db");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE attendance_plans(plan_key TEXT NOT NULL PRIMARY KEY,season_key TEXT NOT NULL,season_label TEXT NOT NULL,category TEXT NOT NULL,official_match_id TEXT NOT NULL,match_code TEXT NOT NULL,home_team TEXT NOT NULL,away_team TEXT NOT NULL,match_date TEXT NOT NULL,kickoff TEXT NOT NULL,venue TEXT NOT NULL,match_status TEXT NOT NULL,previous_match_date TEXT,previous_kickoff TEXT,previous_home_team TEXT,previous_away_team TEXT,previous_venue TEXT,seat TEXT,note TEXT,attended INTEGER NOT NULL,season_ticket_used INTEGER NOT NULL,added_at_utc TEXT NOT NULL,updated_at_utc TEXT NOT NULL,schedule_changed_at_utc TEXT);
                INSERT INTO attendance_plans VALUES('id:shared','2026','2026-27','D1','shared','M-1','A','B','12月2日','14:00','会場','','12月1日','13:00','A','B','旧会場','バックスタンド','自分用メモ',0,1,'2026-12-01T00:00:00.0000000+00:00','2026-12-01T00:00:00.0000000+00:00',NULL);
                PRAGMA user_version=3;
                """;
            command.ExecuteNonQuery();
        }

        var repository = new ScheduleSqliteRepository(path);
        var saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("id:2026:D1:shared", saved.PlanKey);
        Assert.Equal("バックスタンド", saved.Seat);
        Assert.Equal("自分用メモ", saved.Note);
        Assert.Equal("12月1日", saved.PreviousMatchDate);
        Assert.True(saved.SeasonTicketUsed);
        using var verify = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString());
        verify.Open();
        using var query = verify.CreateCommand();
        query.CommandText = "PRAGMA user_version;";
        Assert.Equal(4L, query.ExecuteScalar());
    }

    [Fact]
    public async Task Schedule_refresh_never_recreates_deleted_plan_or_overwrites_concurrent_user_fields()
    {
        var repository = CreateRepository();
        var created = Plan(AttendancePlanIdentity.Create("2026", "D1", "id-1", "M-1", "12月2日", "14:00", "A", "B"), officialId: "id-1");
        await repository.SaveAttendancePlanAsync(created);
        await repository.DeleteAttendancePlanAsync(created.PlanKey);
        Assert.False(await repository.RefreshAttendancePlanAsync(created.PlanKey, created.UpdatedAtUtc,
            created with { MatchDate = "12月10日" }));
        Assert.Empty(await repository.LoadAttendancePlansAsync());

        await repository.SaveAttendancePlanAsync(created);
        await repository.UpdateAttendancePlanNoteAsync(created.PlanKey, "最新メモ", created.UpdatedAtUtc.AddMinutes(1));
        Assert.False(await repository.RefreshAttendancePlanAsync(created.PlanKey, created.UpdatedAtUtc,
            created with { MatchDate = "12月10日" }));
        var saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("12月2日", saved.MatchDate);
        Assert.Equal("最新メモ", saved.Note);
    }

    [Fact]
    public async Task Provisional_refresh_for_reused_code_preserves_the_old_plan_and_private_fields()
    {
        var repository = CreateRepository();
        var created = Plan(AttendancePlanIdentity.Create("2026", "D1", "", "M-1", "12月2日", "14:00", "A", "B"), matchCode: "M-1")
            with { Seat = "バックスタンド", Note = "個人メモ", Attended = true, SeasonTicketUsed = true };
        await repository.SaveAttendancePlanAsync(created);
        var replacement = created with
        {
            HomeTeam = "X", AwayTeam = "Y", MatchDate = "12月10日", Kickoff = "15:00",
            UpdatedAtUtc = created.UpdatedAtUtc.AddMinutes(1)
        };

        Assert.False(await repository.RefreshAttendancePlanAsync(created.PlanKey, created.UpdatedAtUtc, replacement));
        var saved = Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.Equal("A", saved.HomeTeam);
        Assert.Equal("B", saved.AwayTeam);
        Assert.Equal("バックスタンド", saved.Seat);
        Assert.Equal("個人メモ", saved.Note);
        Assert.True(saved.Attended);
        Assert.True(saved.SeasonTicketUsed);
    }

    [Fact]
    public async Task Conditional_plan_delete_rejects_a_stale_or_different_fixture()
    {
        var repository = CreateRepository();
        var saved = Plan(AttendancePlanIdentity.Create("2026", "D1", "", "M-1", "12月2日", "14:00", "A", "B"), matchCode: "M-1");
        await repository.SaveAttendancePlanAsync(saved);
        var wrongFixture = saved with { HomeTeam = "X", AwayTeam = "Y" };

        Assert.False(await repository.DeleteAttendancePlanForFixtureAsync(wrongFixture, saved.UpdatedAtUtc));
        Assert.Single(await repository.LoadAttendancePlansAsync());
        Assert.True(await repository.DeleteAttendancePlanForFixtureAsync(saved, saved.UpdatedAtUtc));
        Assert.Empty(await repository.LoadAttendancePlansAsync());
    }

    [Theory]
    [InlineData("../../other")]
    [InlineData("bad-season")]
    public async Task Invalid_season_key_is_rejected(string key)
    {
        var repository = CreateRepository();
        await Assert.ThrowsAsync<ArgumentException>(() => repository.LoadSeasonAsync(key));
    }

    private static ScheduleSqliteRepository CreateRepository()
        => new(Path.Combine(Path.GetTempPath(), "OneRugbyNavi2-schedule-tests", Guid.NewGuid().ToString("N"), "schedule.db"));

    private static AttendancePlan Plan(string key, string officialId = "", string matchCode = "")
        => new(key, "2026", "2026-27", "D1", officialId, matchCode, "A", "B", "12月2日", "14:00", "会場", "",
            null, null, null, null, null, null, null, false, false, DateTimeOffset.Parse("2026-12-01T00:00:00Z"), DateTimeOffset.Parse("2026-12-01T00:00:00Z"));

    private static ScheduleCategoryWrite Write(string category, object[] matches)
    {
        var json = JsonSerializer.Serialize(matches);
        return new ScheduleCategoryWrite(category, json, matches.Length, true);
    }

    private static object Match(string id) => new { matchId = id, home = "A", away = "B" };
    private static string ReadMatch(string json) => JsonDocument.Parse(json).RootElement[0].GetProperty("matchId").GetString()!;
}
