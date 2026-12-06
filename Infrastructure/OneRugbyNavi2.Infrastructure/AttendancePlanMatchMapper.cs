using OneRugbyNavi2;

namespace OneRugbyNavi2.Infrastructure;

internal static class AttendancePlanMatchMapper
{
    internal static MatchItem ToMatch(AttendancePlan plan,
        Func<string, int, string?>? logoPathResolver = null, bool areScoresHidden = false)
    {
        ArgumentNullException.ThrowIfNull(plan);
        logoPathResolver ??= TeamLogoCatalog.GetLogoPath;

        var seasonStartYear = int.TryParse(plan.SeasonKey, out var year)
            ? year
            : SeasonCatalog.CurrentSeasonStartYear;
        var categoryLabel = plan.CategoryCode switch
        {
            "D1" => "Division 1", "D2" => "Division 2", "D3" => "Division 3",
            "Replacement" => "入替戦", _ => "その他"
        };

        return new MatchItem
        {
            SeasonKey = plan.SeasonKey,
            SeasonLabel = plan.SeasonLabel,
            SeasonStartYear = seasonStartYear,
            CategoryCode = plan.CategoryCode,
            CategoryLabel = categoryLabel,
            Division = categoryLabel,
            Section = plan.MatchCode,
            MatchDate = plan.MatchDate,
            KickoffTime = plan.Kickoff,
            HomeTeam = plan.HomeTeam,
            AwayTeam = plan.AwayTeam,
            Venue = plan.Venue,
            VenueDisplayName = plan.Venue,
            MatchStatus = plan.MatchStatus,
            MatchId = plan.OfficialMatchId,
            MatchCode = plan.MatchCode,
            AreScoresHidden = areScoresHidden,
            HomeLogoPath = logoPathResolver(plan.HomeTeam, seasonStartYear),
            AwayLogoPath = logoPathResolver(plan.AwayTeam, seasonStartYear),
            HomeBadgeText = TeamLogoCatalog.GetBadgeText(plan.HomeTeam),
            AwayBadgeText = TeamLogoCatalog.GetBadgeText(plan.AwayTeam)
        };
    }
}
