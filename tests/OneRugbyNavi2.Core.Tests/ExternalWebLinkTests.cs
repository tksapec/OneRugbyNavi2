using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class ExternalWebLinkTests
{
    [Theory]
    [InlineData("https://club.example.jp/match/1")]
    [InlineData("http://legacy-club.example.jp:8080/fixtures")]
    public void Accepts_http_and_https_links_without_embedded_credentials(string value)
    {
        Assert.True(ExternalWebLink.TryCreateUri(value, out var uri));
        Assert.Equal(value, uri.AbsoluteUri);
    }

    [Theory]
    [InlineData("https://user@club.example.jp/match/1")]
    [InlineData("https://user:password@club.example.jp/match/1")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///etc/passwd")]
    public void Rejects_non_web_schemes_and_embedded_credentials(string value)
    {
        Assert.False(ExternalWebLink.TryCreateUri(value, out _));
    }
}
