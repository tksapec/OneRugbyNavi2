using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

[Collection("Shared AppData")]
public sealed class TeamCatalogFetcherConcurrencyTests
{
    [Theory]
    [InlineData("null")]
    [InlineData("{\"readiness\":0,\"detectedSeasonStartYear\":2026,\"teams\":null}")]
    [InlineData("{\"readiness\":0,\"detectedSeasonStartYear\":2026,\"teams\":[null]}")]
    public async Task Invalid_cached_snapshot_falls_back_after_network_failure(string snapshot)
    {
        var directory = Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "OneRugbyNavi2");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "team-index-2026.json");
        await File.WriteAllTextAsync(path, "{\"schemaVersion\":3,\"snapshot\":" + snapshot + ",\"updatedAt\":\"2026-01-01T00:00:00Z\"}");
        try
        {
            using var client = new HttpClient(new FailingHandler());
            var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2026);
            Assert.True(result.UsedFallback);
            Assert.NotEmpty(result.Snapshot.Teams);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Incomplete_cached_catalog_is_rejected_for_non_2026_seasons()
    {
        var directory = Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "OneRugbyNavi2");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "team-index-2024.json");
        await File.WriteAllTextAsync(path,
            "{\"schemaVersion\":3,\"snapshot\":{\"readiness\":0,\"detectedSeasonStartYear\":2024,\"teams\":[{\"leagueOneTeamId\":\"101\",\"teamName\":\"Club A\",\"divisionCode\":\"DIV1\",\"teamUrl\":\"https://league-one.jp/team/101\"}]},\"updatedAt\":\"2026-01-01T00:00:00Z\"}");
        try
        {
            using var client = new HttpClient(new FailingHandler());
            var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2024);

            Assert.True(result.UsedFallback);
            Assert.Empty(result.Snapshot.Teams);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("https://attacker.example/content/team/2024")]
    [InlineData("http://league-one.jp/content/team/2024")]
    public async Task External_or_downgrade_redirect_keeps_the_last_valid_team_cache(string redirectedTo)
    {
        var cacheRoot = Path.Combine(Path.GetTempPath(), "team-redirect-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(cacheRoot);
        var cachePath = Path.Combine(cacheRoot, "team-index-2024.json");
        var cachedSnapshot = CachedSnapshot();
        var originalBytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 3,
            snapshot = cachedSnapshot,
            updatedAt = DateTimeOffset.UtcNow.AddDays(-2)
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await File.WriteAllBytesAsync(cachePath, originalBytes);
        var handler = new RedirectingHandler(_ => new Uri(redirectedTo));
        using var client = new HttpClient(handler);
        try
        {
            var result = await new TeamCatalogFetcher(client, cacheRoot).GetAsync(2024);

            Assert.True(result.UsedFallback);
            Assert.Equal(new[] { "101", "201", "301" }, result.Snapshot.Teams.Select(team => team.LeagueOneTeamId));
            Assert.Equal(2, handler.Requests.Count);
            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(cachePath));
        }
        finally { if (Directory.Exists(cacheRoot)) Directory.Delete(cacheRoot, recursive: true); }
    }

    [Fact]
    public async Task Relative_same_origin_redirect_is_allowed_and_new_season_logo_host_is_not_trusted()
    {
        var redirectedHandler = new RedirectingHandler(uri => new Uri(uri, "/team-index/2027"), MaliciousLogoCatalogHtml);
        using var client = new HttpClient(redirectedHandler);
        var cacheRoot = Path.Combine(Path.GetTempPath(), "team-logo-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = await new TeamCatalogFetcher(client, cacheRoot).GetAsync(2027);

            Assert.False(result.UsedFallback);
            Assert.Equal(SyncReadiness.Partial, result.Snapshot.Readiness);
            Assert.Equal(3, result.Snapshot.Teams.Count);
            Assert.All(result.Snapshot.Teams, team => Assert.False(TeamLogoSourceUrl.TryCreateUri(team.LogoUrl, out _)));
            Assert.False(File.Exists(Path.Combine(cacheRoot, "team-index-2027.json")));
            Assert.Single(redirectedHandler.Requests);
        }
        finally { if (Directory.Exists(cacheRoot)) Directory.Delete(cacheRoot, recursive: true); }
    }

    private static string CacheRoot => Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "OneRugbyNavi2");

    private static TeamIndexResult CachedSnapshot() => new(SyncReadiness.Ready, 2024,
    [
        new TeamIndexEntry("101", "Club A", "DIV1", "https://league-one.jp/team/101", ""),
        new TeamIndexEntry("201", "Club B", "DIV2", "https://league-one.jp/team/201", ""),
        new TeamIndexEntry("301", "Club C", "DIV3", "https://league-one.jp/team/301", "")
    ]);

    private const string MaliciousLogoCatalogHtml = "<html><body><h2>2027-28シーズン</h2>" +
        "<section id='division-1'><h2>DIVISION 1</h2><a href='/team/501'><img src='https://attacker.example/logo.png' alt='Club A'></a></section>" +
        "<section id='division-2'><h2>DIVISION 2</h2><a href='/team/502'><img src='https://attacker.example/logo.png' alt='Club B'></a></section>" +
        "<section id='division-3'><h2>DIVISION 3</h2><a href='/team/503'><img src='https://attacker.example/logo.png' alt='Club C'></a></section></body></html>";

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new HttpRequestException("simulated offline");
    }

    private sealed class RedirectingHandler(Func<Uri, Uri> redirectTarget, string content = CompleteCatalogHtml)
        : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(content, Encoding.UTF8, "text/html"),
                RequestMessage = new HttpRequestMessage(request.Method, redirectTarget(request.RequestUri!))
            };
            return Task.FromResult(response);
        }
    }

    [Fact]
    public async Task Same_season_fetches_are_serialized_and_cancelled_waiter_does_not_release_gate()
    {
        var handler = new BlockingHandler();
        using var client = new HttpClient(handler);
        var firstFetcher = new TeamCatalogFetcher(client, CacheRoot);
        var secondFetcher = new TeamCatalogFetcher(client, CacheRoot);
        var first = firstFetcher.GetAsync(2024);
        await handler.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        using var cancellation = new CancellationTokenSource();
        var cancelled = secondFetcher.GetAsync(2024, cancellation.Token);
        var second = secondFetcher.GetAsync(2024);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.False(second.IsCompleted);
        handler.Release.TrySetResult();
        var results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, handler.Calls);
        Assert.False(results[0].UsedFallback);
        Assert.False(results[1].UsedFallback);
        Assert.Equal(SyncReadiness.Partial, results[0].Snapshot.Readiness);
        Assert.Equal(SyncReadiness.Partial, results[1].Snapshot.Readiness);
    }

    [Fact]
    public async Task Unreviewed_new_season_catalog_is_partial_and_not_persisted()
    {
        var cacheDirectory = Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "OneRugbyNavi2");
        Directory.CreateDirectory(cacheDirectory);
        var cachePath = Path.Combine(cacheDirectory, "team-index-2024.json");
        File.Delete(cachePath);
        using var client = new HttpClient(new CatalogHandler(CompleteCatalogHtml));
        var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2024);

        Assert.False(result.UsedFallback);
        Assert.Equal(SyncReadiness.Partial, result.Snapshot.Readiness);
        Assert.Equal(3, result.Snapshot.Teams.Count);
        Assert.False(File.Exists(cachePath));
    }

    [Fact]
    public async Task Next_season_catalog_without_reviewed_manifest_is_partial()
    {
        const string html = "<html><body><h2>2027-28シーズン</h2><section id='division-1'><h2>DIVISION 1</h2><a href='/team/501'><span class='name'>Club A</span></a></section><section id='division-2'><h2>DIVISION 2</h2><a href='/team/502'><span class='name'>Club B</span></a></section><section id='division-3'><h2>DIVISION 3</h2><a href='/team/503'><span class='name'>Club C</span></a></section></body></html>";
        using var client = new HttpClient(new CatalogHandler(html));

        var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2027);

        Assert.False(result.UsedFallback);
        Assert.Equal(SyncReadiness.Partial, result.Snapshot.Readiness);
        Assert.Equal(2027, result.Snapshot.DetectedSeasonStartYear);
        Assert.Equal(new[] { "DIV1", "DIV2", "DIV3" }, result.Snapshot.Teams.Select(team => team.DivisionCode));
        Assert.Equal(new[] { "501", "502", "503" }, result.Snapshot.Teams.Select(team => team.LeagueOneTeamId));
    }

    [Fact]
    public async Task Same_season_verified_player_manifest_promotes_complete_team_definition()
    {
        const string season = "2027-28";
        var reviewedCatalog = new PlayerCatalogDocument
        {
            Season = season,
            DistributionFormatVersion = 2,
            DistributionRevision = 5,
            VerifiedTeamCatalog = new VerifiedSeasonTeamCatalog(season, 5,
            [
                new VerifiedTeamDefinition("501", "Club A", "DIV1"),
                new VerifiedTeamDefinition("502", "Club B", "DIV2"),
                new VerifiedTeamDefinition("503", "Club C", "DIV3")
            ])
        };
        using var client = new HttpClient(new FailingHandler());
        var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2027, reviewedCatalog);

        Assert.Equal(SyncReadiness.Ready, result.Snapshot.Readiness);
        Assert.Equal(2027, result.Snapshot.DetectedSeasonStartYear);
        Assert.Equal(new[] { "501", "502", "503" }, result.Snapshot.Teams.Select(team => team.LeagueOneTeamId));
        Assert.Equal("選手データ配信（確認済み）", result.SourceLabel);
        Assert.All(result.Snapshot.Teams, team =>
        {
            Assert.True(TeamOfficialPageLink.TryCreateUri(team.TeamUrl, out _));
            Assert.False(TeamClubPageLink.CanOpenOfficialPage(team.OfficialTeamPageUrl));
        });
    }

    [Theory]
    [InlineData(26, 12, 7, 7)]
    [InlineData(28, 13, 8, 7)]
    public async Task Verified_next_season_catalog_accepts_changed_team_and_division_counts(
        int total, int div1, int div2, int div3)
    {
        const string season = "2027-28";
        var teams = Enumerable.Range(0, total).Select(index => new VerifiedTeamDefinition(
            (500 + index).ToString(), $"Club {index + 1}",
            index < div1 ? "DIV1" : index < div1 + div2 ? "DIV2" : "DIV3")).ToArray();
        var reviewedCatalog = new PlayerCatalogDocument
        {
            Season = season,
            DistributionFormatVersion = 2,
            DistributionRevision = 12,
            VerifiedTeamCatalog = new VerifiedSeasonTeamCatalog(season, 12, teams)
        };
        using var client = new HttpClient(new FailingHandler());

        var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2027, reviewedCatalog);

        Assert.Equal(SyncReadiness.Ready, result.Snapshot.Readiness);
        Assert.Equal(total, result.Snapshot.Teams.Count);
        Assert.Equal(div1, result.Snapshot.Teams.Count(team => team.DivisionCode == "DIV1"));
        Assert.Equal(div2, result.Snapshot.Teams.Count(team => team.DivisionCode == "DIV2"));
        Assert.Equal(div3, result.Snapshot.Teams.Count(team => team.DivisionCode == "DIV3"));
    }

    [Fact]
    public async Task Verified_team_manifest_from_another_season_is_not_reused()
    {
        var reviewedCatalog = new PlayerCatalogDocument
        {
            Season = "2026-27",
            DistributionFormatVersion = 2,
            DistributionRevision = 11,
            VerifiedTeamCatalog = new VerifiedSeasonTeamCatalog("2026-27", 11,
            [
                new VerifiedTeamDefinition("123", "Club A", "DIV1"),
                new VerifiedTeamDefinition("137", "Club B", "DIV2"),
                new VerifiedTeamDefinition("139", "Club C", "DIV3")
            ])
        };
        using var client = new HttpClient(new FailingHandler());

        var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2027, reviewedCatalog);

        Assert.NotEqual(SyncReadiness.Ready, result.Snapshot.Readiness);
        Assert.Empty(result.Snapshot.Teams);
    }

    [Fact]
    public async Task Verified_team_manifest_without_every_division_is_rejected()
    {
        var reviewedCatalog = new PlayerCatalogDocument
        {
            Season = "2027-28",
            DistributionFormatVersion = 2,
            DistributionRevision = 5,
            VerifiedTeamCatalog = new VerifiedSeasonTeamCatalog("2027-28", 5,
            [
                new VerifiedTeamDefinition("501", "Club A", "DIV1"),
                new VerifiedTeamDefinition("502", "Club B", "DIV1")
            ])
        };
        using var client = new HttpClient(new FailingHandler());

        var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2027, reviewedCatalog);

        Assert.NotEqual(SyncReadiness.Ready, result.Snapshot.Readiness);
        Assert.Empty(result.Snapshot.Teams);
    }

    [Fact]
    public async Task Catalog_missing_a_division_is_rejected_for_any_season()
    {
        using var client = new HttpClient(new CatalogHandler(
            "<html><body><h2>2024-25シーズン</h2><section id='division-1'><h2>DIVISION 1</h2><a href='/team/101'><span class='name'>Club A</span></a></section></body></html>"));

        var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2024);

        Assert.True(result.UsedFallback);
        Assert.Empty(result.Snapshot.Teams);
    }

    [Fact]
    public async Task Thin_same_season_response_preserves_complete_cached_division_coverage()
    {
        var directory = Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "OneRugbyNavi2");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "team-index-2024.json");
        var baselineTeams = new[] { "DIV1", "DIV2", "DIV3" }
            .SelectMany((division, index) => Enumerable.Range(1, 4).Select(number => new TeamIndexEntry(
                $"{index}{number}", $"{division} Club {number}", division,
                $"https://league-one.jp/team/{index}{number}", "", "")))
            .ToArray();
        var cached = new
        {
            schemaVersion = 3,
            snapshot = new TeamIndexResult(SyncReadiness.Ready, 2024, baselineTeams),
            updatedAt = DateTimeOffset.UtcNow.AddDays(-2)
        };
        await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(cached, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)));
        try
        {
            using var client = new HttpClient(new CatalogHandler(CompleteCatalogHtml));
            var result = await new TeamCatalogFetcher(client, CacheRoot).GetAsync(2024);

            Assert.True(result.UsedFallback);
            Assert.Equal(12, result.Snapshot.Teams.Count);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Request_deadline_covers_response_body_read()
    {
        using var client = new HttpClient(new SlowBodyHandler());
        var fetcher = new TeamCatalogFetcher(client, CacheRoot, TimeSpan.FromMilliseconds(50));

        var result = await fetcher.GetAsync(2024).WaitAsync(TimeSpan.FromSeconds(3));

        Assert.True(result.UsedFallback);
        Assert.Empty(result.Snapshot.Teams);
    }

    private const string CompleteCatalogHtml = "<html><body><h2>2024-25シーズン</h2><section id='division-1'><h2>DIVISION 1</h2><a href='/team/101'><span class='name'>Club A</span></a></section><section id='division-2'><h2>DIVISION 2</h2><a href='/team/201'><span class='name'>Club B</span></a></section><section id='division-3'><h2>DIVISION 3</h2><a href='/team/301'><span class='name'>Club C</span></a></section></body></html>";

    private sealed class CatalogHandler(string html) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html, Encoding.UTF8, "text/html")
            });
    }

    private sealed class SlowBodyHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new SlowBodyContent()
            });
    }

    private sealed class SlowBodyContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context)
            => Task.Delay(Timeout.InfiniteTimeSpan);

        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context, CancellationToken cancellationToken)
            => Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private sealed class BlockingHandler : HttpMessageHandler
    {
        public readonly TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Calls;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            Entered.TrySetResult();
            await Release.Task.WaitAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(CompleteCatalogHtml, Encoding.UTF8, "text/html") };
        }
    }
}
