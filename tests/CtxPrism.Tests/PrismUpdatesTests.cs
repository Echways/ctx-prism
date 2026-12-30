namespace CtxPrism.Tests;

using System.Net;
using CtxPrism;
using Xunit;

public sealed class PrismUpdatesTests
{
    private static readonly Uri LatestReleaseUri =
        new("https://api.github.com/repos/Echways/ctx-prism/releases/latest");

    [Fact]
    public async Task CheckAsync_ReturnsFutureStableRelease()
    {
        using var http = CreateClient(HttpStatusCode.OK, """
            {
              "tag_name": "v9999.0.0",
              "html_url": "https://github.com/Echways/ctx-prism/releases/tag/v9999.0.0",
              "prerelease": false
            }
            """);

        var updates = new PrismUpdates(http);

        var result = await updates.CheckAsync(PrismUpdates.CurrentVersion, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("9999.0.0", result.Version);
        Assert.Equal(
            new Uri("https://github.com/Echways/ctx-prism/releases/tag/v9999.0.0"),
            result.ReleaseNotes);
    }

    [Fact]
    public async Task CheckAsync_ReturnsNullForOlderRelease()
    {
        using var http = CreateClient(HttpStatusCode.OK, """
            {
              "tag_name": "v0.0.0",
              "html_url": "https://github.com/Echways/ctx-prism/releases/tag/v0.0.0",
              "prerelease": false
            }
            """);

        var updates = new PrismUpdates(http);

        var result = await updates.CheckAsync(PrismUpdates.CurrentVersion, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task CheckAsync_ThrowsForServerError()
    {
        using var http = CreateClient(HttpStatusCode.ServiceUnavailable, "");

        var updates = new PrismUpdates(http);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => updates.CheckAsync(PrismUpdates.CurrentVersion, CancellationToken.None));
    }

    private static HttpClient CreateClient(HttpStatusCode statusCode, string content)
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content)
            });

        return new HttpClient(handler);
    }

    private sealed class FakeHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.Equal(LatestReleaseUri, request.RequestUri);
            return Task.FromResult(responseFactory(request));
        }
    }
}
