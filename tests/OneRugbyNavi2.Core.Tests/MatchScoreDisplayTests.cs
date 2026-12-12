using Xunit;
using System.ComponentModel;

namespace OneRugbyNavi2.Core.Tests;

public class MatchScoreDisplayTests
{
    [Fact]
    public void Explicit_in_progress_status_does_not_expose_live_score_as_final_result()
    {
        var match = new MatchItem { MatchStatus = "LIVE", HomeScore = 28, AwayScore = 21 };

        Assert.False(match.HasResult);
        Assert.Equal("vs", match.ScoreText);
        Assert.Equal("-", match.HomeScoreText);
    }

    [Theory]
    [InlineData(24, 17, "24", "17")]
    [InlineData(0, 0, "0", "0")]
    [InlineData(null, null, "-", "-")]
    [InlineData(24, null, "-", "-")]
    [InlineData(null, 17, "-", "-")]
    public void SeparateRowsShowScoresOnlyWhenBothAreKnown(int? home, int? away, string expectedHome, string expectedAway)
    {
        var match = new MatchItem { HomeScore = home, AwayScore = away };

        Assert.Equal(expectedHome, match.HomeScoreText);
        Assert.Equal(expectedAway, match.AwayScoreText);
    }

    [Fact]
    public void PostponedMatchKeepsItsStatusWithoutInventingScores()
    {
        var match = new MatchItem { MatchStatus = "延期" };

        Assert.Equal("-", match.HomeScoreText);
        Assert.Equal("-", match.AwayScoreText);
        Assert.True(match.HasSpecialStatus);
        Assert.Equal("延期", match.StatusBadgeText);
        Assert.Equal("延期", match.ScoreText);
    }

    [Fact]
    public void ResultVisibilityCanBeToggledAndNotifiesScoreBindings()
    {
        var match = new MatchItem { HomeScore = 24, AwayScore = 17 };
        var changed = new List<string?>();
        match.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        match.AreScoresHidden = true;

        Assert.Equal("••", match.HomeScoreText);
        Assert.Equal("••", match.AwayScoreText);
        Assert.Equal("•• - ••", match.ScoreText);
        Assert.Equal("結果を表示", match.ResultVisibilityActionText);
        Assert.Contains(nameof(MatchItem.HomeScoreText), changed);
        Assert.Contains(nameof(MatchItem.AwayScoreText), changed);
        Assert.Contains(nameof(MatchItem.ScoreText), changed);

        match.AreScoresHidden = false;
        Assert.Equal("24", match.HomeScoreText);
        Assert.Equal("17", match.AwayScoreText);
        Assert.Equal("24 - 17", match.ScoreText);
    }

    [Fact]
    public void Hidden_preference_is_retained_without_a_final_result_but_no_score_is_shown()
    {
        var match = new MatchItem { HomeScore = 24 };

        match.AreScoresHidden = true;

        Assert.True(match.AreScoresHidden);
        Assert.Equal("-", match.HomeScoreText);
        Assert.Equal("-", match.AwayScoreText);
    }

    [Fact]
    public void Global_score_privacy_preference_hides_scores_and_disables_per_match_reveal()
    {
        var match = new MatchItem { HomeScore = 24, AwayScore = 17 };
        match.SetScoreVisibilityPreference(true);
        Assert.True(match.AreScoresHidden);
        Assert.False(match.CanToggleScoreVisibility);
        Assert.Equal("•• - ••", match.ScoreText);

        match.SetScoreVisibilityPreference(false);
        Assert.False(match.AreScoresHidden);
        Assert.True(match.CanToggleScoreVisibility);
        Assert.Equal("24 - 17", match.ScoreText);
    }

    [Fact]
    public void Global_score_privacy_preference_remains_applied_when_live_match_finishes()
    {
        var match = new MatchItem { MatchStatus = "LIVE", HomeScore = 24, AwayScore = 17 };

        match.SetScoreVisibilityPreference(true);
        Assert.True(match.AreScoresHidden);
        Assert.False(match.HasResult);

        match.MatchStatus = "試合終了";

        Assert.True(match.HasResult);
        Assert.Equal("•• - ••", match.ScoreText);
        Assert.Equal("••", match.HomeScoreText);
        Assert.Equal("••", match.AwayScoreText);
    }
}
