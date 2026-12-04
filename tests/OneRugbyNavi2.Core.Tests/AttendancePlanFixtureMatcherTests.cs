using Xunit;
using OneRugbyNavi2.Infrastructure;

namespace OneRugbyNavi2.Core.Tests;

public sealed class AttendancePlanFixtureMatcherTests
{
    [Fact]
    public void OfficialIdMustMatchSeasonAndCategory()
    {
        var plan = CreatePlan();
        var candidates = new[]
        {
            Candidate("2025", "D1", "match-1"),
            Candidate("2026", "D2", "match-1"),
            Candidate("2026", "D1", "match-1")
        };

        Assert.Equal(2, AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, candidates));
    }

    [Fact]
    public void DuplicateOfficialIdWithinSeasonAndCategoryIsAmbiguous()
    {
        var plan = CreatePlan();
        var candidates = new[] { Candidate("2026", "D1", "match-1"), Candidate("2026", "D1", "match-1") };

        Assert.Null(AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, candidates));
    }

    [Fact]
    public void ProvisionalIdentityMustMatchExactlyAndUniquely()
    {
        var plan = CreatePlan(officialId: "", matchCode: "round-2", category: "D2");
        var same = Candidate("2026", "D2", "", "round-2");
        var wrongCategory = Candidate("2026", "D1", "", "round-2");

        Assert.Equal(1, AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, new[] { wrongCategory, same }));
        Assert.Null(AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, new[] { same, same }));
    }

    [Fact]
    public void Reused_match_code_for_different_provisional_fixtures_is_ambiguous()
    {
        var plan = CreatePlan(officialId: "", matchCode: "round-2");
        var candidates = new[]
        {
            Candidate("2026", "D1", "", "round-2"),
            Candidate("2026", "D1", "", "round-2") with { HomeTeam = "Other Home", AwayTeam = "Other Away" }
        };

        Assert.Null(AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, candidates));
    }

    [Theory]
    [InlineData("Replacement")]
    [InlineData("Other")]
    public void Schedule_identity_is_unique_when_match_is_in_non_division_category(string category)
    {
        var match = Match(category, "fixture-1");

        Assert.True(AttendancePlanFixtureMatcher.HasUniqueScheduleIdentity(match, new[] { match }));
        Assert.False(AttendancePlanFixtureMatcher.HasUniqueScheduleIdentity(match,
            new[] { match, Match(category, "fixture-1") }));
    }

    [Fact]
    public void InconsistentPlanKeyIsNotMatched()
    {
        var plan = CreatePlan() with { PlanKey = "id:2026:D2:match-1" };

        Assert.Null(AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, new[] { Candidate("2026", "D1", "match-1") }));
    }

    private static AttendancePlan CreatePlan(string officialId = "match-1", string matchCode = "round-1", string category = "D1")
        => new(AttendancePlanIdentity.Create("2026", category, officialId, matchCode, "2027/01/01", "12:00", "Home", "Away"),
            "2026", "2026-27", category, officialId, matchCode, "Home", "Away", "2027/01/01", "12:00", "Venue", "",
            null, null, null, null, null, null, null, false, false, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    private static AttendancePlanFixtureCandidate Candidate(string season, string category, string id, string code = "round-1")
        => new(season, category, id, code, "2027/01/01", "12:00", "Home", "Away");

    private static MatchItem Match(string category, string id)
        => new()
        {
            SeasonKey = "2026", CategoryCode = category, MatchId = id,
            HomeTeam = "Home", AwayTeam = "Away", MatchDate = "2027/01/01", KickoffTime = "12:00"
        };
}
