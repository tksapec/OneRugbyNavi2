namespace OneRugbyNavi2.Infrastructure;

/// <summary>The identity fields needed to match a stored attendance plan to a schedule row.</summary>
public sealed record AttendancePlanFixtureCandidate(
    string SeasonKey,
    string CategoryCode,
    string? OfficialMatchId,
    string? MatchCode,
    string? MatchDate,
    string? Kickoff,
    string? HomeTeam,
    string? AwayTeam);

/// <summary>Resolves only unambiguous fixtures within the same season and category.</summary>
public static class AttendancePlanFixtureMatcher
{
    public static bool HasUniqueScheduleIdentity(MatchItem match, IEnumerable<MatchItem> candidates)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(candidates);
        var target = CreateIdentity(match);
        return candidates.Count(candidate => string.Equals(CreateIdentity(candidate), target, StringComparison.Ordinal)) == 1;
    }

    public static int? FindUniqueMatchIndex(AttendancePlan plan, IReadOnlyList<AttendancePlanFixtureCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(candidates);

        var expectedKey = AttendancePlanIdentity.Create(plan.SeasonKey, plan.CategoryCode, plan.OfficialMatchId,
            plan.MatchCode, plan.MatchDate, plan.Kickoff, plan.HomeTeam, plan.AwayTeam);
        if (!string.Equals(expectedKey, plan.PlanKey, StringComparison.Ordinal)) return null;

        var hasOfficialId = !string.IsNullOrWhiteSpace(plan.OfficialMatchId);
        var matchIndex = -1;
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (!string.Equals(candidate.SeasonKey, plan.SeasonKey, StringComparison.Ordinal) ||
                !string.Equals(candidate.CategoryCode, plan.CategoryCode, StringComparison.Ordinal)) continue;

            var matches = hasOfficialId
                ? !string.IsNullOrWhiteSpace(candidate.OfficialMatchId) &&
                  string.Equals(candidate.OfficialMatchId, plan.OfficialMatchId, StringComparison.Ordinal)
                : string.Equals(AttendancePlanIdentity.Create(candidate.SeasonKey, candidate.CategoryCode,
                    candidate.OfficialMatchId, candidate.MatchCode, candidate.MatchDate, candidate.Kickoff,
                    candidate.HomeTeam, candidate.AwayTeam), plan.PlanKey, StringComparison.Ordinal);
            if (!matches) continue;
            if (matchIndex >= 0) return null;
            matchIndex = index;
        }

        return matchIndex >= 0 ? matchIndex : null;
    }

    private static string CreateIdentity(MatchItem match)
        => AttendancePlanIdentity.Create(match.SeasonKey,
            string.IsNullOrWhiteSpace(match.CategoryCode) ? match.Division : match.CategoryCode,
            match.MatchId, match.MatchCode, match.MatchDate, match.KickoffTime, match.HomeTeam, match.AwayTeam);
}
