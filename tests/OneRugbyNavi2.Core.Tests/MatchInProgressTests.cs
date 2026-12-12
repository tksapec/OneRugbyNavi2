using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class MatchInProgressTests
{
    [Theory]
    [InlineData("試合中")]
    [InlineData("開催中")]
    [InlineData("LIVE")]
    [InlineData("In Progress")]
    [InlineData("ハーフタイム")]
    [InlineData("前半")]
    [InlineData("後半")]
    [InlineData("延長")]
    public void Recognizes_explicit_in_progress_status(string status)
    {
        var match = new MatchItem { MatchStatus = status };

        Assert.True(match.IsInProgress);
        Assert.True(match.HasSpecialStatus);
    }

    [Fact]
    public void Explicit_live_status_takes_precedence_over_score_presence()
    {
        var match = new MatchItem { MatchStatus = "LIVE", HomeScore = 12, AwayScore = 10 };

        Assert.True(match.IsInProgress);
        Assert.False(match.IsCompleted);
    }

    [Theory]
    [InlineData("ハーフタイム")]
    [InlineData("前半")]
    [InlineData("後半")]
    [InlineData("延長")]
    public void Period_status_is_not_misclassified_as_a_final_score(string status)
    {
        var match = new MatchItem { MatchStatus = status, HomeScore = 18, AwayScore = 12 };

        Assert.True(match.IsInProgress);
        Assert.False(match.IsCompleted);
        Assert.False(match.HasResult);
    }
}
