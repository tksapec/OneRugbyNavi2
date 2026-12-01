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
        await repository.CommitFetchAsync("2026", "2026-27", [Write("D1", [Match("old")])], DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => repository.CommitFetchAsync("2026", "2026-27",
            [Write("D1", [Match("duplicate"), Match("duplicate")])], DateTimeOffset.UtcNow.AddMinutes(1)));
        var snapshot = await repository.LoadSeasonAsync("2026");
        Assert.Equal("old", ReadMatch(snapshot!.Categories["D1"].PayloadJson));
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
        await repository.DeleteAllAsync();
        Assert.Null(await repository.LoadSeasonAsync("2026"));
        Assert.True(File.Exists(repository.DatabasePath));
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

    private static ScheduleCategoryWrite Write(string category, object[] matches)
    {
        var json = JsonSerializer.Serialize(matches);
        return new ScheduleCategoryWrite(category, json, matches.Length, true);
    }

    private static object Match(string id) => new { matchId = id, home = "A", away = "B" };
    private static string ReadMatch(string json) => JsonDocument.Parse(json).RootElement[0].GetProperty("matchId").GetString()!;
}
