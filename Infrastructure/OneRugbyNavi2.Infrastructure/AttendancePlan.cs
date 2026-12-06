namespace OneRugbyNavi2.Infrastructure;

/// <summary>One locally stored match attendance plan. Seat and note are private to this device.</summary>
public sealed record AttendancePlan(
    string PlanKey,
    string SeasonKey,
    string SeasonLabel,
    string CategoryCode,
    string OfficialMatchId,
    string MatchCode,
    string HomeTeam,
    string AwayTeam,
    string MatchDate,
    string Kickoff,
    string Venue,
    string MatchStatus,
    string? PreviousMatchDate,
    string? PreviousKickoff,
    string? PreviousHomeTeam,
    string? PreviousAwayTeam,
    string? PreviousVenue,
    string? Seat,
    string? Note,
    bool Attended,
    bool SeasonTicketUsed,
    DateTimeOffset AddedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? ScheduleChangedAtUtc = null);

/// <summary>Uses the same precedence and provisional identity fields as the schedule fixture store.</summary>
public static class AttendancePlanIdentity
{
    public static string Create(string seasonKey, string category, string? officialMatchId, string? matchCode,
        string? matchDate, string? kickoff, string? home, string? away)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(seasonKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        var season = Uri.EscapeDataString(seasonKey.Trim());
        var division = Uri.EscapeDataString(category.Trim());
        if (!string.IsNullOrWhiteSpace(officialMatchId))
            return $"id:{season}:{division}:{Uri.EscapeDataString(officialMatchId.Trim())}";
        if (!string.IsNullOrWhiteSpace(matchCode))
            return $"code:{season}:{division}:{Uri.EscapeDataString(matchCode.Trim())}";
        return string.Join("|", season, division, matchDate?.Trim() ?? "", kickoff?.Trim() ?? "",
            home?.Trim() ?? "", away?.Trim() ?? "");
    }
}
