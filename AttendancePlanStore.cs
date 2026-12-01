using OneRugbyNavi2.Infrastructure;

namespace OneRugbyNavi2;

internal static class AttendancePlanStore
{
    public const string ScoresHiddenPreferenceKey = "ScoresHidden.v1";

    public static ScheduleSqliteRepository Repository => AppServices.GetRequiredService<ScheduleSqliteRepository>();

    public static AttendancePlan ToPlan(MatchItem match)
    {
        var now = DateTimeOffset.UtcNow;
        var category = string.IsNullOrWhiteSpace(match.CategoryCode) ? match.Division : match.CategoryCode;
        var venue = string.IsNullOrWhiteSpace(match.VenueDisplayName) ? match.VenueCompact : match.VenueDisplayName;
        return new AttendancePlan(
            AttendancePlanIdentity.Create(match.SeasonKey, category, match.MatchId, match.MatchCode, match.MatchDate,
                match.KickoffTime, match.HomeTeam, match.AwayTeam),
            match.SeasonKey, match.SeasonLabel, category, match.MatchId ?? "", match.MatchCode ?? "", match.HomeTeam,
            match.AwayTeam, match.MatchDate, match.KickoffTime, venue, match.MatchStatus,
            null, null, null, null, null, null, null, false, false, now, now);
    }

    public static MatchItem ToMatch(AttendancePlan plan)
    {
        var seasonYear = int.TryParse(plan.SeasonKey, out var year) ? year : SeasonCatalog.CurrentSeasonStartYear;
        var categoryLabel = plan.CategoryCode switch
        {
            "D1" => "Division 1", "D2" => "Division 2", "D3" => "Division 3",
            "Replacement" => "入替戦", _ => "その他"
        };
        return new MatchItem
        {
            SeasonKey = plan.SeasonKey, SeasonLabel = plan.SeasonLabel, SeasonStartYear = seasonYear,
            CategoryCode = plan.CategoryCode, CategoryLabel = categoryLabel, Division = categoryLabel,
            Section = plan.MatchCode, MatchDate = plan.MatchDate, KickoffTime = plan.Kickoff,
            HomeTeam = plan.HomeTeam, AwayTeam = plan.AwayTeam, Venue = plan.Venue,
            VenueDisplayName = plan.Venue, MatchStatus = plan.MatchStatus, MatchId = plan.OfficialMatchId,
            MatchCode = plan.MatchCode, AreScoresHidden = Microsoft.Maui.Storage.Preferences.Get(ScoresHiddenPreferenceKey, false)
        };
    }

    public static string GetDisplayStatus(AttendancePlan plan)
    {
        if (ScheduleSemantics.IsCancelledOrPostponed(plan.MatchStatus)) return "中止・延期";
        if (plan.Attended) return "観戦済み";
        if (!ScheduleSemantics.TryGetMatchStart(int.TryParse(plan.SeasonKey, out var year) ? year : 0,
                plan.MatchDate, plan.Kickoff, out _)) return "日時未定";
        if (plan.ScheduleChangedAtUtc.HasValue) return "日程変更";
        return "予定";
    }

    public static async Task<IReadOnlyList<AttendancePlan>> LoadAndRefreshAsync(CancellationToken cancellationToken = default)
    {
        var plans = await Repository.LoadAttendancePlansAsync(cancellationToken);
        if (plans.Count == 0) return plans;

        var updated = new List<AttendancePlan>(plans.Count);
        var cacheBySeason = new Dictionary<string, ScheduleCacheData?>(StringComparer.Ordinal);
        foreach (var plan in plans)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ScheduleCacheData? cache;
            if (!cacheBySeason.TryGetValue(plan.SeasonKey, out cache))
            {
                try { cache = await ScheduleCacheStore.LoadAsync(plan.SeasonKey, plan.SeasonLabel); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException or Microsoft.Data.Sqlite.SqliteException)
                { updated.Add(plan); continue; }
                cacheBySeason[plan.SeasonKey] = cache;
            }
            var current = cache is null ? null : cache.Div1.Concat(cache.Div2).Concat(cache.Div3).Concat(cache.Replacement).Concat(cache.Other)
                .FirstOrDefault(item => !string.IsNullOrWhiteSpace(plan.OfficialMatchId)
                    ? string.Equals(item.MatchId, plan.OfficialMatchId, StringComparison.Ordinal)
                    : AttendancePlanIdentity.Create(item.SeasonKey, item.CategoryCode, item.MatchId, item.MatchCode,
                        item.Date, item.Kickoff, SeasonCatalog.GetTeamDisplayName(item.Home, item.SeasonStartYear),
                        SeasonCatalog.GetTeamDisplayName(item.Away, item.SeasonStartYear)) == plan.PlanKey);
            if (current is null) { updated.Add(plan); continue; }
            var refreshed = plan with
            {
                SeasonLabel = current.SeasonLabel,
                CategoryCode = current.CategoryCode,
                MatchCode = current.MatchCode,
                HomeTeam = SeasonCatalog.GetTeamDisplayName(current.Home, current.SeasonStartYear),
                AwayTeam = SeasonCatalog.GetTeamDisplayName(current.Away, current.SeasonStartYear),
                MatchDate = current.Date,
                Kickoff = current.Kickoff,
                Venue = VenueNameResolver.Resolve(current.Pref, current.Venue),
                MatchStatus = current.Status,
                UpdatedAtUtc = plan.UpdatedAtUtc
            };
            if (refreshed.SeasonLabel != plan.SeasonLabel || refreshed.CategoryCode != plan.CategoryCode ||
                refreshed.MatchCode != plan.MatchCode || refreshed.HomeTeam != plan.HomeTeam || refreshed.AwayTeam != plan.AwayTeam ||
                refreshed.MatchDate != plan.MatchDate || refreshed.Kickoff != plan.Kickoff || refreshed.Venue != plan.Venue ||
                refreshed.MatchStatus != plan.MatchStatus)
            {
                refreshed = refreshed with { UpdatedAtUtc = DateTimeOffset.UtcNow };
                updated.Add(await Repository.SaveAttendancePlanAsync(refreshed, cancellationToken));
            }
            else updated.Add(plan);
        }
        return updated;
    }
}
