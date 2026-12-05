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
    public void Official_identity_keeps_a_legitimate_reschedule()
    {
        var plan = CreatePlan();
        var moved = Candidate("2026", "D1", "match-1") with { MatchDate = "2027/02/01", Kickoff = "15:00" };

        Assert.Equal(0, AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, new[] { moved }));
    }

    [Theory]
    [InlineData("D1")]
    [InlineData("D2")]
    [InlineData("D3")]
    [InlineData("Replacement")]
    [InlineData("Other")]
    public void Reused_code_with_different_opponents_is_not_matched_in_any_category(string category)
    {
        var plan = CreatePlan(officialId: "", matchCode: "round-2", category: category);
        var differentOpponents = Candidate("2026", category, "", "round-2") with
        {
            HomeTeam = "Other Home", AwayTeam = "Other Away"
        };

        Assert.Null(AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, new[] { differentOpponents }));
    }

    [Fact]
    public void Reused_match_code_matches_only_the_same_provisional_fixture()
    {
        var plan = CreatePlan(officialId: "", matchCode: "round-2");
        var candidates = new[]
        {
            Candidate("2026", "D1", "", "round-2"),
            Candidate("2026", "D1", "", "round-2") with { HomeTeam = "Other Home", AwayTeam = "Other Away" }
        };

        Assert.Equal(0, AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, candidates));
    }

    [Fact]
    public void A_reused_code_does_not_match_a_different_fixture_after_the_old_fixture_disappears()
    {
        var plan = CreatePlan(officialId: "", matchCode: "round-2");
        var replacement = Candidate("2026", "D1", "", "round-2") with
        {
            HomeTeam = "Other Home", AwayTeam = "Other Away"
        };

        Assert.Null(AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, new[] { replacement }));
    }

    [Fact]
    public void Provisional_plan_key_does_not_merge_fallback_team_delimiter_collisions()
    {
        var plan = CreatePlan(officialId: "", matchCode: "") with
        {
            PlanKey = AttendancePlanIdentity.Create("2026", "D1", "", "", "date|12:00", "Home", "Away", ""),
            MatchDate = "date|12:00", Kickoff = "Home", HomeTeam = "Away", AwayTeam = ""
        };
        var candidate = Candidate("2026", "D1", "", "") with
        {
            MatchDate = "date", Kickoff = "12:00|Home", HomeTeam = "Away", AwayTeam = ""
        };

        Assert.Null(AttendancePlanFixtureMatcher.FindUniqueMatchIndex(plan, new[] { candidate }));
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
