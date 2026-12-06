using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class TeamLogoSourceUrlTests
{
    [Theory]
    [InlineData("https://league-one.s3.ap-northeast-1.amazonaws.com/team/logo.png")]
    [InlineData("https://league-one.s3-ap-northeast-1.amazonaws.com/team/logo.png")]
    public void Accepts_known_league_one_logo_hosts(string source)
    {
        Assert.True(TeamLogoSourceUrl.TryCreateUri(source, out _));
    }

    [Theory]
    [InlineData("https://127.0.0.1/private.png")]
    [InlineData("https://attacker.example/logo.png")]
    [InlineData("https://attacker.example@league-one.s3.ap-northeast-1.amazonaws.com/logo.png")]
    [InlineData("https://league-one.s3.ap-northeast-1.amazonaws.com:8443/logo.png")]
    [InlineData("http://league-one.s3.ap-northeast-1.amazonaws.com/logo.png")]
    public void Rejects_nonofficial_hosts_credentials_and_nonstandard_ports(string source)
    {
        Assert.False(TeamLogoSourceUrl.TryCreateUri(source, out _));
    }
}
