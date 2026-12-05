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

    public static bool SameFixture(AttendancePlan left, AttendancePlan right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (!SameScope(left.SeasonKey, left.CategoryCode, right.SeasonKey, right.CategoryCode)) return false;
        var leftId = left.OfficialMatchId?.Trim() ?? "";
        var rightId = right.OfficialMatchId?.Trim() ?? "";
        if (leftId.Length > 0 || rightId.Length > 0)
            return leftId.Length > 0 && rightId.Length > 0 && string.Equals(leftId, rightId, StringComparison.Ordinal);
        return SameProvisionalIdentity(left.MatchCode, left.MatchDate, left.Kickoff, left.HomeTeam, left.AwayTeam,
            right.MatchCode, right.MatchDate, right.Kickoff, right.HomeTeam, right.AwayTeam);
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
                : string.IsNullOrWhiteSpace(candidate.OfficialMatchId) &&
                  SameProvisionalIdentity(plan.MatchCode, plan.MatchDate, plan.Kickoff, plan.HomeTeam, plan.AwayTeam,
                      candidate.MatchCode, candidate.MatchDate, candidate.Kickoff, candidate.HomeTeam, candidate.AwayTeam);
            if (!matches) continue;
            if (matchIndex >= 0) return null;
            matchIndex = index;
        }

        return matchIndex >= 0 ? matchIndex : null;
    }

    private static bool SameScope(string seasonA, string categoryA, string seasonB, string categoryB)
        => string.Equals(seasonA, seasonB, StringComparison.Ordinal) &&
           string.Equals(categoryA, categoryB, StringComparison.Ordinal);

    private static bool SameProvisionalIdentity(string? codeA, string? dateA, string? kickoffA, string? homeA, string? awayA,
        string? codeB, string? dateB, string? kickoffB, string? homeB, string? awayB)
    {
        var normalizedCodeA = codeA?.Trim() ?? "";
        var normalizedCodeB = codeB?.Trim() ?? "";
        if (normalizedCodeA.Length > 0 || normalizedCodeB.Length > 0)
            return normalizedCodeA.Length > 0 && normalizedCodeB.Length > 0 &&
                   string.Equals(normalizedCodeA, normalizedCodeB, StringComparison.Ordinal) &&
                   string.Equals(homeA?.Trim(), homeB?.Trim(), StringComparison.Ordinal) &&
                   string.Equals(awayA?.Trim(), awayB?.Trim(), StringComparison.Ordinal);
        return string.Equals(dateA?.Trim(), dateB?.Trim(), StringComparison.Ordinal) &&
               string.Equals(kickoffA?.Trim(), kickoffB?.Trim(), StringComparison.Ordinal) &&
               string.Equals(homeA?.Trim(), homeB?.Trim(), StringComparison.Ordinal) &&
               string.Equals(awayA?.Trim(), awayB?.Trim(), StringComparison.Ordinal);
    }

    private static string CreateIdentity(MatchItem match)
    {
        var season = Uri.EscapeDataString(match.SeasonKey.Trim());
        var category = Uri.EscapeDataString((string.IsNullOrWhiteSpace(match.CategoryCode) ? match.Division : match.CategoryCode).Trim());
        var id = match.MatchId?.Trim() ?? "";
        if (id.Length > 0) return $"id:{season}:{category}:{Uri.EscapeDataString(id)}";
        var code = match.MatchCode?.Trim() ?? "";
        return code.Length > 0
            ? $"code:{season}:{category}:{Uri.EscapeDataString(code)}:{Uri.EscapeDataString(match.HomeTeam.Trim())}:{Uri.EscapeDataString(match.AwayTeam.Trim())}"
            : $"fallback:{season}:{category}:{Uri.EscapeDataString(match.MatchDate.Trim())}:{Uri.EscapeDataString(match.KickoffTime.Trim())}:{Uri.EscapeDataString(match.HomeTeam.Trim())}:{Uri.EscapeDataString(match.AwayTeam.Trim())}";
    }
}
