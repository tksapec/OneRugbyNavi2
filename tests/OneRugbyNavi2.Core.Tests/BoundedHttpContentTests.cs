using System.Net;
using System.Text;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class BoundedHttpContentTests
{
    [Fact]
    public async Task Rejects_content_larger_than_the_configured_byte_limit()
    {
        using var client = new HttpClient(new ResponseHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("12345", Encoding.UTF8)
        }));

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            BoundedHttpContent.GetStringAsync(client, new Uri("https://league-one.jp/schedule"), 4, CancellationToken.None));
    }

    [Fact]
    public async Task Rejects_a_response_whose_final_request_origin_changed()
    {
        using var client = new HttpClient(new ResponseHandler(request => new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, new Uri("https://attacker.example/final")),
            Content = new StringContent("ok")
        }));

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            BoundedHttpContent.GetStringAsync(client, new Uri("https://league-one.jp/schedule"), 16, CancellationToken.None));
    }

    [Fact]
    public async Task Reads_a_same_origin_response_within_the_limit()
    {
        using var client = new HttpClient(new ResponseHandler(request => new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = request,
            Content = new StringContent("ok")
        }));

        var result = await BoundedHttpContent.GetStringAsync(
            client, new Uri("https://league-one.jp/schedule"), 16, CancellationToken.None);

        Assert.Equal("ok", result.Text);
    }

    private sealed class ResponseHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responseFactory(request));
    }
}
