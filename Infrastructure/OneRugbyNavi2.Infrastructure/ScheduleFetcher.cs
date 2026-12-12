using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using HtmlAgilityPack;

namespace OneRugbyNavi2
{
    public static class ScheduleFetcher
    {
        private const string ScheduleBaseUrl = "https://league-one.jp/schedule/";

        public sealed class SeasonOption
        {
            public string SeasonKey { get; set; } = "";
            public string SeasonLabel { get; set; } = "";
        }

        public sealed class BroadcastLink
        {
            public string Text { get; set; } = "";
            public string Url { get; set; } = "";
        }

        public sealed class Item
        {
            public string SeasonKey { get; set; } = "";
            public string SeasonLabel { get; set; } = "";
            public int SeasonStartYear { get; set; }
            public string CategoryCode { get; set; } = "";
            public string CategoryLabel { get; set; } = "";
            public string Division { get; set; } = "";
            public string Round { get; set; } = "";
            public string Date { get; set; } = "";
            public string Kickoff { get; set; } = "";
            public string Conference { get; set; } = "";
            public string Home { get; set; } = "";
            public string Away { get; set; } = "";
            public string Pref { get; set; } = "";
            public string Venue { get; set; } = "";
            public int? HomeScore { get; set; }
            public int? AwayScore { get; set; }
            public string Status { get; set; } = "";
            public string MatchId { get; set; } = "";
            public string MatchCode { get; set; } = "";
            public string MatchInfoUrl { get; set; } = "";
            public string PreviewUrl { get; set; } = "";
            public string ReportUrl { get; set; } = "";
            public string BroadcastText { get; set; } = "";
            public List<BroadcastLink> BroadcastLinks { get; set; } = new();
            public string SourceUrl { get; set; } = "";
        }

        public sealed class FetchAllResult
        {
            public List<SeasonOption> Seasons { get; init; } = new();
            public string SeasonKey { get; init; } = "";
            public string SeasonLabel { get; init; } = "";
            public DateTimeOffset FetchedAt { get; init; } = DateTimeOffset.Now;
            public List<Item> Div1 { get; init; } = new();
            public List<Item> Div2 { get; init; } = new();
            public List<Item> Div3 { get; init; } = new();
            public List<Item> Replacement { get; init; } = new();
            public List<Item> Other { get; init; } = new();
            public string? Div1Error { get; init; }
            public string? Div2Error { get; init; }
            public string? Div3Error { get; init; }
            public string? ReplacementError { get; init; }
            public string? OtherError { get; init; }
            public string? ResultsError { get; init; }
            public string? DataConsistencyWarning { get; init; }

            public bool HasAnyData =>
                Div1.Count > 0 ||
                Div2.Count > 0 ||
                Div3.Count > 0 ||
                Replacement.Count > 0 ||
                Other.Count > 0 ||
                Div1Error is null || Div2Error is null || Div3Error is null || ReplacementError is null || OtherError is null;

            public IEnumerable<string> GetErrors()
            {
                if (!string.IsNullOrWhiteSpace(Div1Error)) yield return $"D1: {Div1Error}";
                if (!string.IsNullOrWhiteSpace(Div2Error)) yield return $"D2: {Div2Error}";
                if (!string.IsNullOrWhiteSpace(Div3Error)) yield return $"D3: {Div3Error}";
                if (!string.IsNullOrWhiteSpace(ReplacementError)) yield return $"入替戦: {ReplacementError}";
                if (!string.IsNullOrWhiteSpace(OtherError)) yield return $"その他: {OtherError}";
                if (!string.IsNullOrWhiteSpace(ResultsError)) yield return $"Schedule: {ResultsError}";
            }
        }

        private sealed class CategoryDefinition
        {
            public string TabId { get; init; } = "";
            public string Code { get; init; } = "";
            public string Label { get; init; } = "";
        }

        private sealed class DivisionFetchResult
        {
            public string Division { get; init; } = "";
            public string SourceUrl { get; init; } = "";
            public List<Item> Items { get; init; } = new();
            public string? Error { get; init; }
        }

        private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(30),
        };
        private static readonly TimeSpan OverallRefreshTimeout = TimeSpan.FromSeconds(60);

        public static Task<FetchAllResult> FetchAllAsync() => FetchSeasonAsync(null);

        public static Task<FetchAllResult> FetchSeasonAsync(string? seasonKey, CancellationToken cancellationToken = default)
            => FetchSeasonAsync(seasonKey, Http, OverallRefreshTimeout, cancellationToken);

        internal static async Task<FetchAllResult> FetchSeasonAsync(string? seasonKey, HttpClient httpClient,
            TimeSpan overallTimeout, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(httpClient);
            if (overallTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(overallTimeout));
            using var deadline = new CancellationTokenSource(overallTimeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
            return await FetchSeasonCoreAsync(seasonKey, httpClient, cancellationToken, deadline.Token, linked.Token);
        }

        private static async Task<FetchAllResult> FetchSeasonCoreAsync(string? seasonKey, HttpClient httpClient,
            CancellationToken callerToken, CancellationToken deadlineToken, CancellationToken refreshToken)
        {
            var requestedKey = string.IsNullOrWhiteSpace(seasonKey)
                ? SeasonCatalog.CurrentSeasonKey
                : seasonKey.Trim();
            var detailUrl = $"{ScheduleBaseUrl}?year={Uri.EscapeDataString(requestedKey)}";

            var seasons = new List<SeasonOption>();
            var detailedDiv1 = new List<Item>();
            var detailedDiv2 = new List<Item>();
            var detailedDiv3 = new List<Item>();
            var replacement = new List<Item>();
            var other = new List<Item>();
            string? detailError = null;

            try
            {
                var html = (await BoundedHttpContent.GetStringAsync(
                    httpClient, new Uri(detailUrl), 4 * 1024 * 1024, refreshToken)).Text;
                var doc = new HtmlDocument();
                doc.LoadHtml(html);

                seasons = ParseSeasons(doc);
                var selectedSeason = SelectSeason(seasons, requestedKey);
                var categories = ParseCategories(doc);
                if (!HasRecognizedDetailSchema(doc))
                {
                    detailError = "The official schedule detail page structure was not recognized.";
                }

                foreach (var category in categories)
                {
                    var items = ParseCategory(doc, category, selectedSeason, detailUrl);
                    switch (category.Code)
                    {
                        case "D1":
                            detailedDiv1.AddRange(items);
                            break;
                        case "D2":
                            detailedDiv2.AddRange(items);
                            break;
                        case "D3":
                            detailedDiv3.AddRange(items);
                            break;
                        case "Replacement":
                            replacement.AddRange(items);
                            break;
                        default:
                            other.AddRange(items);
                            break;
                    }
                }
            }
            catch (OperationCanceledException) when (callerToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException) when (deadlineToken.IsCancellationRequested)
            {
                detailError = "The overall schedule refresh timed out.";
            }
            catch (OperationCanceledException)
            {
                detailError = "The schedule detail request timed out.";
            }
            catch (Exception ex)
            {
                detailError = ex.Message;
            }

            EnsureSeasonOption(seasons, requestedKey);
            var selected = SelectSeason(seasons, requestedKey);

            var tableTasks = new[]
            {
                FetchScheduleTableAsync(selected, "D1", httpClient, callerToken, deadlineToken, refreshToken),
                FetchScheduleTableAsync(selected, "D2", httpClient, callerToken, deadlineToken, refreshToken),
                FetchScheduleTableAsync(selected, "D3", httpClient, callerToken, deadlineToken, refreshToken)
            };
            var tableResults = await Task.WhenAll(tableTasks);

            var tableDiv1 = tableResults.First(result => result.Division == "D1");
            var tableDiv2 = tableResults.First(result => result.Division == "D2");
            var tableDiv3 = tableResults.First(result => result.Division == "D3");

            string? dataConsistencyWarning = null;
            if (int.TryParse(selected.SeasonKey, out var selectedSeasonYear))
            {
                try
                {
                    var catalogUrl = $"https://league-one.jp/team/?year={Uri.EscapeDataString(selected.SeasonKey)}";
                    var catalogHtml = (await BoundedHttpContent.GetStringAsync(
                        httpClient, new Uri(catalogUrl), 4 * 1024 * 1024, refreshToken)).Text;
                    var currentCatalog = TeamIndexParser.Parse(catalogHtml, selectedSeasonYear, catalogUrl);
                    if (currentCatalog.Readiness == SyncReadiness.Ready)
                    {
                        dataConsistencyWarning = BuildDivisionConsistencyWarning(
                            tableDiv1.Items, tableDiv2.Items, tableDiv3.Items, currentCatalog.Teams, selectedSeasonYear);
                    }
                }
                catch (OperationCanceledException) when (callerToken.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    // Keep schedule data available when the optional live index check fails.
                }
            }

            var div1 = MergeRegularSeason(tableDiv1.Items, detailedDiv1);
            var div2 = MergeRegularSeason(tableDiv2.Items, detailedDiv2);
            var div3 = MergeRegularSeason(tableDiv3.Items, detailedDiv3);

#if DEBUG
            Debug.WriteLine($"Schedule rows season={selected.SeasonKey} D1={div1.Count}, D2={div2.Count}, D3={div3.Count}, Replacement={replacement.Count}, Other={other.Count}");
#endif

            var hasRegularData = div1.Count + div2.Count + div3.Count > 0;
            var hasAnyData = hasRegularData || replacement.Count + other.Count > 0 ||
                tableDiv1.Error is null || tableDiv2.Error is null || tableDiv3.Error is null;

            return new FetchAllResult
            {
                Seasons = seasons,
                SeasonKey = selected.SeasonKey,
                SeasonLabel = selected.SeasonLabel,
                FetchedAt = DateTimeOffset.Now,
                Div1 = div1,
                Div2 = div2,
                Div3 = div3,
                Replacement = Deduplicate(replacement),
                Other = Deduplicate(other),
                DataConsistencyWarning = dataConsistencyWarning,
                Div1Error = tableDiv1.Error,
                Div2Error = tableDiv2.Error,
                Div3Error = tableDiv3.Error,
                ReplacementError = detailError,
                OtherError = detailError,
                ResultsError = !hasAnyData
                    ? detailError ?? "No schedule data was found on the official League One pages."
                    : null
            };
        }

        internal static string? BuildDivisionConsistencyWarning(
            IReadOnlyCollection<Item> div1,
            IReadOnlyCollection<Item> div2,
            IReadOnlyCollection<Item> div3,
            IReadOnlyCollection<TeamIndexEntry> currentTeams,
            int seasonStartYear = 2026)
        {
            var scheduleDivisionByTeam = div1.SelectMany(item => new[] { (item.Home, Division: "DIV1"), (item.Away, Division: "DIV1") })
                .Concat(div2.SelectMany(item => new[] { (item.Home, Division: "DIV2"), (item.Away, Division: "DIV2") }))
                .Concat(div3.SelectMany(item => new[] { (item.Home, Division: "DIV3"), (item.Away, Division: "DIV3") }))
                .GroupBy(entry => SeasonCatalog.NormalizeTeamName(entry.Item1, seasonStartYear), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(entry => entry.Division).Distinct().ToArray(), StringComparer.Ordinal);

            var conflicts = currentTeams
                .Where(team => scheduleDivisionByTeam.TryGetValue(SeasonCatalog.NormalizeTeamName(team.TeamName, seasonStartYear), out var scheduleDivisions) &&
                               scheduleDivisions.Any(division => !string.Equals(division, team.DivisionCode, StringComparison.Ordinal)))
                .Select(team => team.TeamName)
                .ToList();
            return conflicts.Count == 0
                ? null
                : $"公式チーム一覧とDivision別日程で所属が一致しないチームがあります: {string.Join("、", conflicts)}。各公式ページの表示を保持しています。";
        }

        internal static bool HasRecognizedDetailSchema(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            return HasRecognizedDetailSchema(doc);
        }

        private static bool HasRecognizedDetailSchema(HtmlDocument doc)
        {
            var categoryLinks = doc.DocumentNode.SelectNodes(
                "//div[contains(@class,'tab-content-wrap')]//ul[contains(@class,'tab-links')]//a[@href]");
            if (categoryLinks is { Count: > 0 }) return true;

            return doc.DocumentNode.SelectSingleNode("//div[@id='tab1' or @id='tab2' or @id='tab3' or @id='tab4']") is not null;
        }

        private static async Task<DivisionFetchResult> FetchScheduleTableAsync(SeasonOption season, string division,
            HttpClient httpClient, CancellationToken callerToken, CancellationToken deadlineToken, CancellationToken refreshToken)
        {
            var sourceUrl = SeasonCatalog.ScheduleTableUrl(season.SeasonKey, division.ToLowerInvariant());
            if (string.IsNullOrWhiteSpace(sourceUrl))
            {
                return new DivisionFetchResult
                {
                    Division = division,
                    SourceUrl = sourceUrl,
                    Error = "Invalid schedule-table URL."
                };
            }

            try
            {
                var html = (await BoundedHttpContent.GetStringAsync(
                    httpClient, new Uri(sourceUrl), 4 * 1024 * 1024, refreshToken)).Text;
                var parsed = ScheduleTableParser.ParseWithReadiness(html, season.SeasonKey, division, sourceUrl);
                var items = parsed.Items;
                return new DivisionFetchResult
                {
                    Division = division,
                    SourceUrl = sourceUrl,
                    Items = items,
                    Error = parsed.Recognized ? null : "The annual schedule table structure was not recognized."
                };
            }
            catch (OperationCanceledException) when (callerToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException) when (deadlineToken.IsCancellationRequested)
            {
                return new DivisionFetchResult { Division = division, SourceUrl = sourceUrl, Error = "The overall schedule refresh timed out." };
            }
            catch (OperationCanceledException)
            {
                return new DivisionFetchResult { Division = division, SourceUrl = sourceUrl, Error = "The schedule-table request timed out." };
            }
            catch (Exception ex)
            {
                return new DivisionFetchResult
                {
                    Division = division,
                    SourceUrl = sourceUrl,
                    Error = ex.Message
                };
            }
        }

        internal static List<Item> MergeRegularSeason(IEnumerable<Item> annualItems, IEnumerable<Item> detailItems)
        {
            // Collapse duplicate rows with the same confirmed fixture identity first. Otherwise
            // duplicate schedule rows can make one id-less live update look ambiguous.
            var result = NormalizeCachedMatches(annualItems);
            var details = detailItems.ToList();
            var ambiguous = FindAmbiguousItems(result.Concat(details));
            foreach (var detail in details)
            {
                NormalizeTeamNames(detail);
                var candidates = result.Where(item => !ambiguous.Contains(item) && !ambiguous.Contains(detail) && IsSameFixture(item, detail)).Take(2).ToArray();
                var existing = candidates.Length == 1 ? candidates[0] : null;
                if (existing == null)
                {
                    result.Add(detail);
                    continue;
                }

                ApplyLiveDetails(existing, detail);
            }

            return Deduplicate(result);
        }

        internal static List<Item> NormalizeCachedMatches(IEnumerable<Item> items)
        {
            var result = new List<Item>();
            var all = items.ToList();
            var ambiguous = FindAmbiguousItems(all);
            foreach (var candidate in all)
            {
                NormalizeTeamNames(candidate);
                var candidates = result.Where(item =>
                    !ambiguous.Contains(item) && !ambiguous.Contains(candidate) && IsSameFixture(item, candidate) && HasSameFixtureDateOrId(item, candidate)).Take(2).ToArray();
                var existing = candidates.Length == 1 ? candidates[0] : null;
                if (existing == null)
                {
                    result.Add(candidate);
                    continue;
                }

                MergeCachedMatch(existing, candidate);
            }

            return result;
        }

        private static void MergeCachedMatch(Item target, Item incoming, bool restoreResult = true)
        {
            if (string.IsNullOrWhiteSpace(target.SeasonKey)) target.SeasonKey = incoming.SeasonKey;
            if (string.IsNullOrWhiteSpace(target.SeasonLabel)) target.SeasonLabel = incoming.SeasonLabel;
            if (target.SeasonStartYear <= 0) target.SeasonStartYear = incoming.SeasonStartYear;
            if (string.IsNullOrWhiteSpace(target.CategoryCode)) target.CategoryCode = incoming.CategoryCode;
            if (string.IsNullOrWhiteSpace(target.CategoryLabel)) target.CategoryLabel = incoming.CategoryLabel;
            if (string.IsNullOrWhiteSpace(target.Division)) target.Division = incoming.Division;
            if (string.IsNullOrWhiteSpace(target.Date)) target.Date = incoming.Date;
            if (string.IsNullOrWhiteSpace(target.Round)) target.Round = incoming.Round;
            if (string.IsNullOrWhiteSpace(target.Kickoff)) target.Kickoff = incoming.Kickoff;
            if (string.IsNullOrWhiteSpace(target.Conference)) target.Conference = incoming.Conference;
            if (string.IsNullOrWhiteSpace(target.Pref)) target.Pref = incoming.Pref;
            if (string.IsNullOrWhiteSpace(target.Venue)) target.Venue = incoming.Venue;
            if (restoreResult)
            {
                var targetHasNoScores = !target.HomeScore.HasValue && !target.AwayScore.HasValue;
                if (targetHasNoScores && !ScheduleSemantics.IsInProgress(target.Status) &&
                    incoming.HomeScore.HasValue && incoming.AwayScore.HasValue && IsConfirmedFinishedStatus(incoming.Status))
                {
                    target.HomeScore = incoming.HomeScore;
                    target.AwayScore = incoming.AwayScore;
                }
                if (targetHasNoScores && (string.IsNullOrWhiteSpace(target.Status) || target.Status == "未定") &&
                    !string.IsNullOrWhiteSpace(incoming.Status) &&
                    (!incoming.HomeScore.HasValue && !incoming.AwayScore.HasValue || IsConfirmedFinishedStatus(incoming.Status)))
                    target.Status = incoming.Status;
            }
            if (string.IsNullOrWhiteSpace(target.MatchId)) target.MatchId = incoming.MatchId;
            if (string.IsNullOrWhiteSpace(target.MatchCode)) target.MatchCode = incoming.MatchCode;
            if (string.IsNullOrWhiteSpace(target.MatchInfoUrl)) target.MatchInfoUrl = incoming.MatchInfoUrl;
            if (string.IsNullOrWhiteSpace(target.ReportUrl)) target.ReportUrl = incoming.ReportUrl;
            if (string.IsNullOrWhiteSpace(target.PreviewUrl)) target.PreviewUrl = incoming.PreviewUrl;
            if (string.IsNullOrWhiteSpace(target.BroadcastText)) target.BroadcastText = incoming.BroadcastText;
            if (target.BroadcastLinks.Count == 0 && incoming.BroadcastLinks.Count > 0)
                target.BroadcastLinks = incoming.BroadcastLinks;
            if (string.IsNullOrWhiteSpace(target.SourceUrl)) target.SourceUrl = incoming.SourceUrl;
        }

        internal static List<Item> SelectDivisionWithCache(
            IEnumerable<Item> currentSchedule,
            IEnumerable<Item> cachedItems,
            string? error)
        {
            var current = currentSchedule.ToList();
            var cachedList = cachedItems.ToList();
            if (string.IsNullOrWhiteSpace(error))
            {
                return EnrichWithCachedResults(current, cachedList);
            }

            // A failed annual source can still contain parsed rows. Keep those
            // fresh rows and use the cache only to fill holes in the response.
            var ambiguous = FindAmbiguousItems(current.Concat(cachedList));
            foreach (var cached in cachedList)
            {
                var candidates = current.Where(item =>
                    !ambiguous.Contains(item) && !ambiguous.Contains(cached) && IsSameFixture(item, cached) && HasSameFixtureDateOrId(item, cached)).Take(2).ToArray();
                var existing = candidates.Length == 1 ? candidates[0] : null;
                if (existing is null)
                {
                    current.Add(cached);
                    continue;
                }

                MergeCachedMatch(existing, cached, CanRestoreCachedResult(existing.Status));
            }

            return current;
        }

        internal static List<Item> EnrichWithCachedResults(
            IEnumerable<Item> currentSchedule,
            IEnumerable<Item> cachedItems)
        {
            var previous = cachedItems.ToArray();
            var result = currentSchedule.ToList();
            var ambiguous = FindAmbiguousItems(result.Concat(previous));
            foreach (var match in result)
            {
                if (match.HomeScore.HasValue || match.AwayScore.HasValue || !CanRestoreCachedResult(match.Status))
                {
                    continue;
                }

                if (ScheduleSemantics.IsInProgress(match.Status))
                {
                    continue;
                }

                var candidates = previous.Where(cached =>
                    !ambiguous.Contains(match) && !ambiguous.Contains(cached) && cached.HomeScore.HasValue && cached.AwayScore.HasValue &&
                    IsConfirmedFinishedStatus(cached.Status) &&
                    IsSameFixture(match, cached) && HasSameFixtureDateOrId(match, cached)).Take(2).ToArray();
                var cachedResult = candidates.Length == 1 ? candidates[0] : null;
                if (cachedResult == null)
                {
                    continue;
                }

                match.HomeScore ??= cachedResult.HomeScore;
                match.AwayScore ??= cachedResult.AwayScore;
                match.Status = cachedResult.Status;
                if (string.IsNullOrWhiteSpace(match.MatchId)) match.MatchId = cachedResult.MatchId;
                if (string.IsNullOrWhiteSpace(match.MatchCode)) match.MatchCode = cachedResult.MatchCode;
                if (string.IsNullOrWhiteSpace(match.MatchInfoUrl)) match.MatchInfoUrl = cachedResult.MatchInfoUrl;
                if (string.IsNullOrWhiteSpace(match.ReportUrl)) match.ReportUrl = cachedResult.ReportUrl;
                if (string.IsNullOrWhiteSpace(match.PreviewUrl)) match.PreviewUrl = cachedResult.PreviewUrl;
            }

            return result;
        }

        private static bool CanRestoreCachedResult(string? status)
        {
            var value = status?.Trim() ?? "";
            return value.Length == 0 || value is "試合前" or "未定" or "試合終了" or "Full-Time";
        }

        private static bool IsConfirmedFinishedStatus(string? status)
            => ScheduleSemantics.IsCompleted(status, null, null);

        private static bool HasSameFixtureDateOrId(Item left, Item right)
        {
            if (HasOfficialId(left) && HasOfficialId(right) &&
                string.Equals(left.MatchId, right.MatchId, StringComparison.Ordinal))
            {
                return true;
            }

            var leftDate = NormalizeDateKey(left.Date);
            var rightDate = NormalizeDateKey(right.Date);
            return leftDate.Length > 0 && string.Equals(leftDate, rightDate, StringComparison.Ordinal);
        }

        private static void NormalizeTeamNames(Item item)
        {
            item.Home = SeasonCatalog.NormalizeTeamName(item.Home, item.SeasonStartYear);
            item.Away = SeasonCatalog.NormalizeTeamName(item.Away, item.SeasonStartYear);
        }

        private static bool IsSameFixture(Item left, Item right)
        {
            if (!string.IsNullOrWhiteSpace(left.SeasonKey) && !string.IsNullOrWhiteSpace(right.SeasonKey) &&
                !string.Equals(left.SeasonKey, right.SeasonKey, StringComparison.Ordinal))
                return false;
            if (left.SeasonStartYear > 0 && right.SeasonStartYear > 0 && left.SeasonStartYear != right.SeasonStartYear)
                return false;
            if (!string.IsNullOrWhiteSpace(left.CategoryCode) && !string.IsNullOrWhiteSpace(right.CategoryCode))
            {
                var leftCategory = ScheduleSemantics.NormalizeCategoryCode(left.CategoryCode);
                var rightCategory = ScheduleSemantics.NormalizeCategoryCode(right.CategoryCode);
                if (leftCategory != rightCategory || (leftCategory == "Other" &&
                    !string.Equals(left.CategoryCode, right.CategoryCode, StringComparison.OrdinalIgnoreCase)))
                    return false;
            }
            if (HasOfficialId(left) && HasOfficialId(right) && !string.Equals(left.MatchId, right.MatchId, StringComparison.Ordinal))
                return false;
            if (HasOfficialId(left) && HasOfficialId(right) &&
                string.Equals(left.MatchId, right.MatchId, StringComparison.Ordinal))
            {
                return true;
            }

            var seasonYear = left.SeasonStartYear > 0 ? left.SeasonStartYear : right.SeasonStartYear;
            if ((left.SeasonStartYear > 0 && right.SeasonStartYear > 0 && left.SeasonStartYear != right.SeasonStartYear) ||
                !SeasonCatalog.AreSameTeamName(left.Home, right.Home, seasonYear) ||
                !SeasonCatalog.AreSameTeamName(left.Away, right.Away, seasonYear))
            {
                return false;
            }

            var leftDate = NormalizeDateKey(left.Date);
            var rightDate = NormalizeDateKey(right.Date);
            if (!string.IsNullOrWhiteSpace(leftDate) &&
                !string.IsNullOrWhiteSpace(rightDate) &&
                string.Equals(leftDate, rightDate, StringComparison.Ordinal))
            {
                return true;
            }

            return !string.IsNullOrWhiteSpace(left.Round) &&
                   string.Equals(left.Round, right.Round, StringComparison.Ordinal);
        }

        private static bool HasOfficialId(Item item)
        {
            return Uri.TryCreate(item.MatchInfoUrl, UriKind.Absolute, out var uri) &&
                   uri.Scheme == Uri.UriSchemeHttps &&
                   string.Equals(uri.Host, "league-one.jp", StringComparison.OrdinalIgnoreCase) &&
                   !string.IsNullOrWhiteSpace(item.MatchId) &&
                   string.Equals(ParseMatchId(uri.AbsolutePath), item.MatchId, StringComparison.Ordinal);
        }

        private static void ApplyLiveDetails(Item target, Item detail)
        {
            if (IsInProgressStatus(detail.Status) && !detail.HomeScore.HasValue && !detail.AwayScore.HasValue)
            {
                target.HomeScore = null;
                target.AwayScore = null;
            }
            if (ShouldUseIncomingDate(target.Date, detail.Date)) target.Date = detail.Date;
            if (!string.IsNullOrWhiteSpace(detail.Round)) target.Round = detail.Round;
            if (ShouldUseIncomingValue(target.Kickoff, detail.Kickoff)) target.Kickoff = detail.Kickoff;
            if (!string.IsNullOrWhiteSpace(detail.Conference)) target.Conference = detail.Conference;
            if (ShouldUseIncomingValue(target.Pref, detail.Pref)) target.Pref = detail.Pref;
            if (ShouldUseIncomingValue(target.Venue, detail.Venue)) target.Venue = detail.Venue;
            if (detail.HomeScore.HasValue || detail.AwayScore.HasValue)
            {
                target.HomeScore = detail.HomeScore;
                target.AwayScore = detail.AwayScore;
                if ((!detail.HomeScore.HasValue || !detail.AwayScore.HasValue) && string.IsNullOrWhiteSpace(detail.Status))
                    target.Status = "";
            }
            if (!string.IsNullOrWhiteSpace(detail.Status)) target.Status = detail.Status;
            if (!string.IsNullOrWhiteSpace(detail.MatchId)) target.MatchId = detail.MatchId;
            if (!string.IsNullOrWhiteSpace(detail.MatchCode)) target.MatchCode = detail.MatchCode;
            if (!string.IsNullOrWhiteSpace(detail.MatchInfoUrl)) target.MatchInfoUrl = detail.MatchInfoUrl;
            if (!string.IsNullOrWhiteSpace(detail.PreviewUrl)) target.PreviewUrl = detail.PreviewUrl;
            if (!string.IsNullOrWhiteSpace(detail.ReportUrl)) target.ReportUrl = detail.ReportUrl;
            if (!string.IsNullOrWhiteSpace(detail.BroadcastText)) target.BroadcastText = detail.BroadcastText;
            if (detail.BroadcastLinks.Count > 0) target.BroadcastLinks = detail.BroadcastLinks;

            if (target.HomeScore.HasValue && target.AwayScore.HasValue &&
                (string.IsNullOrWhiteSpace(target.Status) || string.Equals(target.Status, "試合前", StringComparison.Ordinal)))
            {
                target.Status = "試合終了";
            }
        }

        private static bool IsInProgressStatus(string? status)
            => ScheduleSemantics.IsInProgress(status);

        private static bool ShouldUseIncomingDate(string currentValue, string incomingValue)
        {
            if (string.IsNullOrWhiteSpace(incomingValue))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(currentValue))
            {
                return true;
            }

            var currentAmbiguous = IsAmbiguousDate(currentValue);
            var incomingAmbiguous = IsAmbiguousDate(incomingValue);
            return currentAmbiguous && !incomingAmbiguous;
        }

        private static bool ShouldUseIncomingValue(string currentValue, string incomingValue)
        {
            if (string.IsNullOrWhiteSpace(incomingValue))
            {
                return false;
            }

            return string.IsNullOrWhiteSpace(currentValue) ||
                   string.Equals(currentValue, "未定", StringComparison.Ordinal) ||
                   !string.Equals(incomingValue, "未定", StringComparison.Ordinal);
        }

        private static bool IsAmbiguousDate(string value)
        {
            var normalized = Clean(value);
            return normalized.Contains("or", StringComparison.OrdinalIgnoreCase) ||
                   Regex.Matches(normalized, @"\d{1,2}月").Count > 1;
        }

        private static string NormalizeDateKey(string value)
        {
            var normalized = Clean(value)
                .Replace("（", "(", StringComparison.Ordinal)
                .Replace("）", ")", StringComparison.Ordinal);
            return Regex.Replace(normalized, @"\([^)]*\)", "")
                .Replace(" ", "", StringComparison.Ordinal);
        }

        private static List<Item> Deduplicate(IEnumerable<Item> items)
        {
            var all = items.ToList();
            var result = new List<Item>();
            var ambiguous = FindAmbiguousItems(all);
            foreach (var item in all)
            {
                if (!ambiguous.Contains(item) && result.Any(existing => !ambiguous.Contains(existing) && IsSameFixture(existing, item)))
                {
                    continue;
                }

                result.Add(item);
            }

            return result;
        }

        private static HashSet<Item> FindAmbiguousItems(IEnumerable<Item> items)
        {
            var all = items.Distinct().ToList();
            var buckets = new Dictionary<string, List<Item>>(StringComparer.Ordinal);
            var itemKeys = new Dictionary<Item, string[]>(all.Count);
            foreach (var item in all)
            {
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var year in new[] { 0, 2025, 2026 })
                {
                    var home = SeasonCatalog.GetTeamIdentityKey(item.Home, year);
                    var away = SeasonCatalog.GetTeamIdentityKey(item.Away, year);
                    if (home.Length > 0 && away.Length > 0) keys.Add($"T:{home}\0{away}");
                }
                if (HasOfficialId(item)) keys.Add("I:" + item.MatchId);
                itemKeys[item] = keys.ToArray();
                foreach (var key in keys)
                {
                    if (!buckets.TryGetValue(key, out var bucket)) buckets.Add(key, bucket = new List<Item>());
                    bucket.Add(item);
                }
            }

            var ambiguous = new HashSet<Item>();
            foreach (var candidate in all)
            {
                if (HasOfficialId(candidate)) continue;
                var possibleMatches = new HashSet<Item>();
                var matchCount = 0;
                foreach (var key in itemKeys[candidate])
                {
                    foreach (var other in buckets[key])
                    {
                        if (ReferenceEquals(candidate, other) || !possibleMatches.Add(other)) continue;
                        if (IsSameFixture(candidate, other) && ++matchCount > 1)
                        {
                            ambiguous.Add(candidate);
                            break;
                        }
                    }
                    if (ambiguous.Contains(candidate)) break;
                }
            }
            return ambiguous;
        }

        private static List<SeasonOption> ParseSeasons(HtmlDocument doc)
        {
            var options = doc.DocumentNode.SelectNodes("//select[@id='season-select']/option");
            if (options == null)
            {
                return new List<SeasonOption>();
            }

            return options
                .Select(option => new SeasonOption
                {
                    SeasonKey = Clean(option.GetAttributeValue("value", "")),
                    SeasonLabel = Clean(option.InnerText)
                })
                .Where(option => !string.IsNullOrWhiteSpace(option.SeasonKey) && !string.IsNullOrWhiteSpace(option.SeasonLabel))
                .GroupBy(option => option.SeasonKey, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();
        }

        private static void EnsureSeasonOption(List<SeasonOption> seasons, string seasonKey)
        {
            if (seasons.Any(season => string.Equals(season.SeasonKey, seasonKey, StringComparison.Ordinal)))
            {
                return;
            }

            seasons.Insert(0, new SeasonOption
            {
                SeasonKey = seasonKey,
                SeasonLabel = SeasonCatalog.ToSeasonLabel(seasonKey)
            });
        }

        private static SeasonOption SelectSeason(IReadOnlyList<SeasonOption> seasons, string? requestedKey)
        {
            var selected = !string.IsNullOrWhiteSpace(requestedKey)
                ? seasons.FirstOrDefault(season => string.Equals(season.SeasonKey, requestedKey, StringComparison.Ordinal))
                : seasons.FirstOrDefault(season => string.Equals(season.SeasonKey, SeasonCatalog.CurrentSeasonKey, StringComparison.Ordinal))
                  ?? seasons.FirstOrDefault();

            if (selected != null)
            {
                return selected;
            }

            var key = string.IsNullOrWhiteSpace(requestedKey) ? SeasonCatalog.CurrentSeasonKey : requestedKey.Trim();
            return new SeasonOption
            {
                SeasonKey = key,
                SeasonLabel = SeasonCatalog.ToSeasonLabel(key)
            };
        }

        private static List<CategoryDefinition> ParseCategories(HtmlDocument doc)
        {
            var links = doc.DocumentNode.SelectNodes("//div[contains(@class,'tab-content-wrap')]//ul[contains(@class,'tab-links')]//a[@href]");
            var categories = new List<CategoryDefinition>();
            if (links != null)
            {
                foreach (var link in links)
                {
                    var href = link.GetAttributeValue("href", "");
                    var hashIndex = href.IndexOf('#');
                    var tabId = hashIndex >= 0 ? href[(hashIndex + 1)..] : "";
                    if (string.IsNullOrWhiteSpace(tabId))
                    {
                        continue;
                    }

                    var text = Clean(link.InnerText);
                    var (code, label) = NormalizeCategory(text, categories.Count + 1);
                    categories.Add(new CategoryDefinition
                    {
                        TabId = tabId,
                        Code = code,
                        Label = label
                    });
                }
            }

            if (categories.Count > 0)
            {
                return categories;
            }

            return new List<CategoryDefinition>
            {
                new() { TabId = "tab1", Code = "D1", Label = "D1" },
                new() { TabId = "tab2", Code = "D2", Label = "D2" },
                new() { TabId = "tab3", Code = "D3", Label = "D3" },
                new() { TabId = "tab4", Code = "Replacement", Label = "入替戦" }
            };
        }

        private static (string Code, string Label) NormalizeCategory(string value, int index)
        {
            var text = NormalizeSpaces(value);
            if (text.Contains("DIVISION 1", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(text, @"\bD1\b", RegexOptions.IgnoreCase))
            {
                return ("D1", "D1");
            }

            if (text.Contains("DIVISION 2", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(text, @"\bD2\b", RegexOptions.IgnoreCase))
            {
                return ("D2", "D2");
            }

            if (text.Contains("DIVISION 3", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(text, @"\bD3\b", RegexOptions.IgnoreCase))
            {
                return ("D3", "D3");
            }

            if (text.Contains("入替", StringComparison.Ordinal))
            {
                return ("Replacement", "入替戦");
            }

            return ($"Other{index}", string.IsNullOrWhiteSpace(text) ? "その他" : text);
        }

        private static List<Item> ParseCategory(HtmlDocument doc, CategoryDefinition category, SeasonOption season, string sourceUrl)
        {
            var tab = doc.DocumentNode.SelectSingleNode($"//div[@id='{category.TabId}']");
            var cards = tab?.SelectNodes(".//div[contains(concat(' ', normalize-space(@class), ' '), ' c-schedule ')]");
            var list = new List<Item>();
            if (cards == null)
            {
                return list;
            }

            foreach (var card in cards)
            {
                var item = ParseScheduleCard(card, category, season, sourceUrl);
                if (item != null)
                {
                    list.Add(item);
                }
            }

            return list;
        }

        private static Item? ParseScheduleCard(HtmlNode card, CategoryDefinition category, SeasonOption season, string sourceUrl)
        {
            var titleText = Clean(card.SelectSingleNode(".//div[contains(@class,'ttl-wrap')]//h3")?.InnerText);
            var placeText = Clean(card.SelectSingleNode(".//p[contains(@class,'place')]")?.InnerText);
            var dateNode = card.SelectSingleNode(".//div[contains(@class,'datetime')]//p[contains(@class,'date')]");
            var dateText = ParseDotDate(dateNode);
            var dow = Clean(card.SelectSingleNode(".//div[contains(@class,'datetime')]//span[contains(@class,'youbi')]")?.InnerText);
            var kickoff = Clean(card.SelectSingleNode(".//div[contains(@class,'datetime')]//p[contains(@class,'time')]")?.InnerText);

            var homeNode = card.SelectSingleNode(".//ul[contains(concat(' ', normalize-space(@class), ' '), ' game ')]//li[contains(concat(' ', normalize-space(@class), ' '), ' home ')]");
            var awayNode = card.SelectSingleNode(".//ul[contains(concat(' ', normalize-space(@class), ' '), ' game ')]//li[contains(concat(' ', normalize-space(@class), ' '), ' away ')]");
            if (homeNode == null || awayNode == null)
            {
                return null;
            }

            var infoAnchor = card.SelectSingleNode(".//a[contains(@class,'btn-match-detail')]");
            var previewAnchor = card.SelectSingleNode(".//a[contains(@href,'/match_previews/')]");
            var reportAnchor = card.SelectSingleNode(".//a[contains(@href,'/match_reports/')]");
            var matchInfoUrl = ToAbsoluteUrl(infoAnchor?.GetAttributeValue("href", ""));
            var matchCode = ParseMatchCode(titleText);
            var homeScore = ParseNullableScore(Clean(homeNode.SelectSingleNode(".//p[contains(@class,'score')]")?.InnerText));
            var awayScore = ParseNullableScore(Clean(awayNode.SelectSingleNode(".//p[contains(@class,'score')]")?.InnerText));
            var (pref, venue) = SplitPlace(placeText);
            var broadcastLinks = ParseBroadcastLinks(card);
            var seasonStartYear = SeasonCatalog.ParseSeasonStartYear(season.SeasonKey);

            return new Item
            {
                SeasonKey = season.SeasonKey,
                SeasonLabel = season.SeasonLabel,
                SeasonStartYear = seasonStartYear,
                CategoryCode = category.Code,
                CategoryLabel = category.Label,
                Division = category.Label,
                Round = ParseRoundFromTitle(titleText),
                Date = MergeDate(ToJapaneseDate(dateText), BracketDow(dow)),
                Kickoff = kickoff,
                Conference = seasonStartYear == 2026 && category.Code == "D1" ? "" : ParseConferenceFromTitle(titleText),
                Home = SeasonCatalog.NormalizeTeamName(GetTeamName(homeNode), seasonStartYear),
                Away = SeasonCatalog.NormalizeTeamName(GetTeamName(awayNode), seasonStartYear),
                Pref = pref,
                Venue = venue,
                HomeScore = homeScore,
                AwayScore = awayScore,
                Status = ParseStatus(Clean(infoAnchor?.InnerText), kickoff, homeScore, awayScore),
                MatchId = ParseMatchId(matchInfoUrl),
                MatchCode = matchCode,
                MatchInfoUrl = matchInfoUrl,
                PreviewUrl = ToAbsoluteUrl(previewAnchor?.GetAttributeValue("href", "")),
                ReportUrl = ToAbsoluteUrl(reportAnchor?.GetAttributeValue("href", "")),
                BroadcastText = string.Join(" / ", broadcastLinks.Select(link => link.Text).Where(text => !string.IsNullOrWhiteSpace(text)).Distinct()),
                BroadcastLinks = broadcastLinks,
                SourceUrl = sourceUrl
            };
        }

        private static List<BroadcastLink> ParseBroadcastLinks(HtmlNode card)
        {
            var anchors = card.SelectNodes(".//dl[contains(@class,'broadcast')]//a[@href]");
            if (anchors == null)
            {
                return new List<BroadcastLink>();
            }

            return anchors
                .Select(anchor => new BroadcastLink
                {
                    Text = Clean(anchor.InnerText),
                    Url = ToAbsoluteUrl(anchor.GetAttributeValue("href", ""))
                })
                .Where(link => !string.IsNullOrWhiteSpace(link.Text))
                .ToList();
        }

        private static string GetTeamName(HtmlNode teamNode)
        {
            var preferred = teamNode.SelectSingleNode(".//p[contains(concat(' ', normalize-space(@class), ' '), ' name ') and contains(concat(' ', normalize-space(@class), ' '), ' only-pc ')]");
            if (preferred != null)
            {
                return Clean(preferred.InnerText);
            }

            return Clean(teamNode.SelectSingleNode(".//p[contains(concat(' ', normalize-space(@class), ' '), ' name ')]")?.InnerText);
        }

        private static string ParseRoundFromTitle(string title)
        {
            foreach (var pattern in new[]
            {
                @"第\d+節",
                @"第[１２12一二]戦",
                @"準々決勝",
                @"準決勝",
                @"3位決定戦／決勝",
                @"3位決定戦",
                @"決勝",
                @"プレーオフトーナメント"
            })
            {
                var match = Regex.Match(title, pattern);
                if (match.Success)
                {
                    return match.Value;
                }
            }

            return ParseMatchCode(title);
        }

        private static string ParseConferenceFromTitle(string title)
        {
            var match = Regex.Match(
                title,
                @"(カンファレンス[AB]|交流戦|準々決勝|準決勝|3位決定戦／決勝|3位決定戦|決勝|D1/D2入替戦|D2/D3入替戦|D1\s*\d+位vsD2\s*\d+位|D2\s*\d+位vsD3\s*\d+位)");
            return match.Success ? Clean(match.Groups[1].Value) : "";
        }

        private static string ParseMatchCode(string title)
        {
            var match = Regex.Match(title, @"\((?<code>[^()]+)\)\s*$");
            return match.Success ? Clean(match.Groups["code"].Value) : "";
        }

        private static string ParseMatchId(string url)
        {
            var match = Regex.Match(url, @"/match/(?<id>\d+)");
            return match.Success ? match.Groups["id"].Value : "";
        }

        private static string ParseStatus(string infoText, string kickoff, int? homeScore, int? awayScore)
        {
            var match = Regex.Match(infoText, @"\((.+)\)");
            if (match.Success)
            {
                return Clean(match.Groups[1].Value);
            }

            if (string.Equals(Clean(kickoff), "未定", StringComparison.Ordinal))
            {
                return "未定";
            }

            if (homeScore.HasValue && awayScore.HasValue)
            {
                return "試合終了";
            }

            return "試合前";
        }

        private static int? ParseNullableScore(string text)
        {
            var cleaned = Clean(text).Replace(" ", "", StringComparison.Ordinal);
            return int.TryParse(cleaned, out var score) ? score : null;
        }

        private static string ParseDotDate(HtmlNode? dateNode)
        {
            if (dateNode == null)
            {
                return "";
            }

            var match = Regex.Match(Clean(dateNode.InnerText), @"\d{1,2}\.\d{1,2}");
            return match.Success ? match.Value : "";
        }

        private static (string Pref, string Venue) SplitPlace(string placeText)
        {
            var match = Regex.Match(placeText, @"^(.*)\s+\((.+)\)$");
            if (!match.Success)
            {
                return ("", placeText);
            }

            return (Clean(match.Groups[2].Value), Clean(match.Groups[1].Value));
        }

        private static string ToJapaneseDate(string text)
        {
            var match = Regex.Match(text, @"(?<month>\d{1,2})\.(?<day>\d{1,2})");
            if (!match.Success)
            {
                return text;
            }

            return $"{int.Parse(match.Groups["month"].Value)}月{int.Parse(match.Groups["day"].Value)}日";
        }

        private static string ToAbsoluteUrl(string? href)
        {
            href = Clean(href);
            if (string.IsNullOrWhiteSpace(href))
            {
                return "";
            }

            if (href.StartsWith("//", StringComparison.Ordinal))
            {
                return $"https:{href}";
            }

            var baseUri = new Uri("https://league-one.jp/");

            if (href.StartsWith("/", StringComparison.Ordinal))
            {
                return new Uri(baseUri, href).ToString();
            }

            if (Uri.TryCreate(href, UriKind.Absolute, out var absolute))
            {
                return absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps
                    ? absolute.ToString()
                    : "";
            }

            return Uri.TryCreate(baseUri, href, out var relative)
                ? relative.ToString()
                : "";
        }

        private static string MergeDate(string date, string dowWithParen)
        {
            if (string.IsNullOrEmpty(date)) return dowWithParen;
            if (string.IsNullOrEmpty(dowWithParen)) return date;
            return $"{date}{dowWithParen}";
        }

        private static string BracketDow(string dow)
        {
            dow = Clean(dow);
            if (string.IsNullOrEmpty(dow)) return "";
            if (dow.Contains("(") || dow.Contains(")") || dow.Contains("（") || dow.Contains("）")) return dow;
            return $"({dow})";
        }

        private static string Clean(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";

            return NormalizeSpaces(HtmlEntity.DeEntitize(value)
                .Replace("\u00A0", " ", StringComparison.Ordinal)
                .Replace("\r", " ", StringComparison.Ordinal)
                .Replace("\n", " ", StringComparison.Ordinal));
        }

        private static string NormalizeSpaces(string value)
        {
            return Regex.Replace(value, @"\s+", " ").Trim();
        }
    }
}
