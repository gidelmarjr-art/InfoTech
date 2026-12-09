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
    public async Task CheckAsync_ReturnsAvailable_WithDeterministicInstallerAndChecksumUrls()
    {
        using var client = CreateClient(ReleaseFeed("v99.1.0"));

        UpdateCheckResult result = await UpdateService.CheckAsync(client, ReleaseFeedUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.Available, result.Status);
        Assert.NotNull(result.Release);
        Assert.Equal("https://github.com/gidelmarjr-art/InfoTech/releases/tag/v99.1.0", result.Release!.ReleaseUrl);
        Assert.Equal(
            "https://github.com/gidelmarjr-art/InfoTech/releases/download/v99.1.0/InfoTech-99.1.0-Setup.exe",
            result.Release.Installer!.DownloadUrl.ToString());
        Assert.Equal(
            "https://github.com/gidelmarjr-art/InfoTech/releases/download/v99.1.0/InfoTech-99.1.0-Setup.exe.sha256",
            result.Release.InstallerChecksum!.DownloadUrl.ToString());
    }

    [Fact]
    public async Task CheckAsync_ReturnsNoRelease_WhenFeedHasNoEntry()
    {
        using var client = CreateClient("<feed xmlns=\"http://www.w3.org/2005/Atom\" />");

        UpdateCheckResult result = await UpdateService.CheckAsync(client, ReleaseFeedUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.NoRelease, result.Status);
    }

    [Fact]
    public async Task CheckAsync_ReturnsFailed_WhenFeedIsUnavailable()
    {
        using var client = new HttpClient(new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

        UpdateCheckResult result = await UpdateService.CheckAsync(client, ReleaseFeedUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.Failed, result.Status);
    }

    [Fact]
    public async Task CheckAsync_ReturnsFailed_WhenFeedIsInvalid()
    {
        using var client = CreateClient("<feed>");

        UpdateCheckResult result = await UpdateService.CheckAsync(client, ReleaseFeedUrl, CancellationToken.None);

        Assert.Equal(UpdateCheckStatus.Failed, result.Status);
    }

    private static readonly Uri ReleaseFeedUrl = new("https://github.com/gidelmarjr-art/InfoTech/releases.atom");

    private static HttpClient CreateClient(string feed) => new(new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(feed, Encoding.UTF8, "application/atom+xml"),
    }));

    private static string ReleaseFeed(string tag) => $"""
        <?xml version="1.0" encoding="utf-8"?>
        <feed xmlns="http://www.w3.org/2005/Atom">
          <entry>
            <id>tag:github.com,2008:Repository/1/{tag}</id>
            <link rel="alternate" href="https://github.com/gidelmarjr-art/InfoTech/releases/tag/{tag}" />
          </entry>
        </feed>
        """;
}
