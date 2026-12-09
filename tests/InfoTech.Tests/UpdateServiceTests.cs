using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InfoTech.Updates;
using Xunit;

namespace InfoTech.Tests;

public sealed class UpdateServiceTests
{
    [Fact]
    public async Task CheckAsync_ReturnsAvailable_WhenReleaseIsNewerAndHasTrustedAssets()
    {
        const string json = """
            { "tag_name": "v99.1.0", "body": "Correções", "html_url": "https://github.com/gidelmarjr-art/InfoTech/releases/tag/v99.1.0", "assets": [
              { "name": "InfoTech-99.1.0-Setup.exe", "browser_download_url": "https://github.com/gidelmarjr-art/InfoTech/releases/download/v99.1.0/InfoTech-99.1.0-Setup.exe", "size": 123 },
              { "name": "InfoTech-99.1.0-Setup.exe.sha256", "browser_download_url": "https://github.com/gidelmarjr-art/InfoTech/releases/download/v99.1.0/InfoTech-99.1.0-Setup.exe.sha256", "size": 80 }
            ] }
            """;
        using var client = CreateClient(json);

        UpdateCheckResult result = await UpdateService.CheckAsync(client, LatestUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.Available, result.Status);
        Assert.NotNull(result.Release);
        Assert.NotNull(result.Release!.Installer);
        Assert.NotNull(result.Release.InstallerChecksum);
        Assert.Equal("Correções", result.Release.Notes);
    }

    [Fact]
    public async Task CheckAsync_IgnoresAssetsOutsideGitHub()
    {
        const string json = """
            { "tag_name": "v99.1.0", "assets": [
              { "name": "InfoTech-99.1.0-Setup.exe", "browser_download_url": "https://example.test/InfoTech-99.1.0-Setup.exe", "size": 123 }
            ] }
            """;
        using var client = CreateClient(json);

        UpdateCheckResult result = await UpdateService.CheckAsync(client, LatestUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.Available, result.Status);
        Assert.NotNull(result.Release);
        Assert.Null(result.Release!.Installer);
    }

    [Fact]
    public async Task CheckAsync_ReturnsNoRelease_WhenGitHubReturnsNotFound()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound)));

        UpdateCheckResult result = await UpdateService.CheckAsync(client, LatestUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.NoRelease, result.Status);
    }

    [Fact]
    public async Task CheckAsync_ReturnsFailed_WhenReleaseJsonIsInvalid()
    {
        using var client = CreateClient("{ \"tag_name\": \"versão-inválida\" }");

        UpdateCheckResult result = await UpdateService.CheckAsync(client, LatestUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.Failed, result.Status);
    }

    [Fact]
    public async Task CheckAsync_UsesReleaseFeed_WhenGitHubApiRateLimitIsExceeded()
    {
        const string feed = """
            <?xml version="1.0" encoding="utf-8"?>
            <feed xmlns="http://www.w3.org/2005/Atom">
              <entry>
                <id>tag:github.com,2008:Repository/1/v99.1.0</id>
                <link rel="alternate" href="https://github.com/gidelmarjr-art/InfoTech/releases/tag/v99.1.0" />
              </entry>
            </feed>
            """;
        using var client = new HttpClient(new StubHttpMessageHandler((request, _) =>
            request.RequestUri == LatestUrl
                ? CreateRateLimitedResponse()
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(feed, Encoding.UTF8, "application/atom+xml"),
                }));

        UpdateCheckResult result = await UpdateService.CheckAsync(client, LatestUrl, ReleaseFeedUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.Available, result.Status);
        Assert.NotNull(result.Release);
        Assert.Empty(result.Release!.Assets);
        Assert.Equal("https://github.com/gidelmarjr-art/InfoTech/releases/tag/v99.1.0", result.Release.ReleaseUrl);
    }

    private static readonly Uri LatestUrl = new("https://api.github.com/repos/gidelmarjr-art/InfoTech/releases/latest");
    private static readonly Uri ReleaseFeedUrl = new("https://github.com/gidelmarjr-art/InfoTech/releases.atom");

    private static HttpResponseMessage CreateRateLimitedResponse()
    {
        var response = new HttpResponseMessage(HttpStatusCode.Forbidden);
        response.Headers.TryAddWithoutValidation("X-RateLimit-Remaining", "0");
        return response;
    }

    private static HttpClient CreateClient(string json) => new(new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json"),
    }));
}
