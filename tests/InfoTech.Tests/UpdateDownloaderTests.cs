using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InfoTech.Updates;
using Xunit;

namespace InfoTech.Tests;

public sealed class UpdateDownloaderTests
{
    [Fact]
    public async Task DownloadAndStartAsync_OpensInstaller_WhenChecksumMatches()
    {
        byte[] installerBytes = Encoding.UTF8.GetBytes("instalador de teste");
        string checksum = Convert.ToHexString(SHA256.HashData(installerBytes)).ToLowerInvariant();
        UpdateRelease release = CreateRelease(installerBytes, checksum);
        string directory = CreateTemporaryDirectory();
        string? started = null;

        try
        {
            using var client = CreateClient(installerBytes, checksum);
            await UpdateDownloader.DownloadAndStartAsync(
                release,
                progress: null,
                CancellationToken.None,
                client,
                _ => directory,
                path => started = path);

            Assert.NotNull(started);
            Assert.Equal(installerBytes, File.ReadAllBytes(started!));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public async Task DownloadAndStartAsync_DeletesFileAndDoesNotOpen_WhenChecksumDiffers()
    {
        byte[] installerBytes = Encoding.UTF8.GetBytes("instalador corrompido");
        string checksum = new string('0', 64);
        UpdateRelease release = CreateRelease(installerBytes, checksum);
        string directory = CreateTemporaryDirectory();
        bool started = false;

        try
        {
            using var client = CreateClient(installerBytes, checksum);
            await Assert.ThrowsAsync<InvalidDataException>(() => UpdateDownloader.DownloadAndStartAsync(
                release,
                progress: null,
                CancellationToken.None,
                client,
                _ => directory,
                _ => started = true));

            Assert.False(started);
            Assert.Empty(Directory.GetFiles(directory));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public async Task DownloadAndStartAsync_RespectsCancellation_BeforeWritingAFile()
    {
        byte[] installerBytes = Encoding.UTF8.GetBytes("instalador");
        UpdateRelease release = CreateRelease(installerBytes, Convert.ToHexString(SHA256.HashData(installerBytes)).ToLowerInvariant());
        string directory = CreateTemporaryDirectory();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        try
        {
            using var client = new HttpClient(new StubHttpMessageHandler((_, token) =>
            {
                token.ThrowIfCancellationRequested();
                return new HttpResponseMessage(HttpStatusCode.OK);
            }));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => UpdateDownloader.DownloadAndStartAsync(
                release,
                progress: null,
                cancellation.Token,
                client,
                _ => directory,
                _ => throw new InvalidOperationException("O instalador não deveria ser aberto.")));

            Assert.False(Directory.Exists(directory));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    private static UpdateRelease CreateRelease(byte[] installerBytes, string checksum)
    {
        const string installerName = "InfoTech-99.1.0-Setup.exe";
        Uri installerUrl = new("https://github.com/gidelmarjr-art/InfoTech/releases/download/v99.1.0/InfoTech-99.1.0-Setup.exe");
        Uri checksumUrl = new("https://github.com/gidelmarjr-art/InfoTech/releases/download/v99.1.0/InfoTech-99.1.0-Setup.exe.sha256");
        return new UpdateRelease(
            new Version(99, 1, 0),
            string.Empty,
            "https://github.com/gidelmarjr-art/InfoTech/releases/tag/v99.1.0",
            [
                new UpdateAsset(installerName, installerUrl, installerBytes.Length),
                new UpdateAsset(installerName + ".sha256", checksumUrl, checksum.Length),
            ]);
    }

    private static HttpClient CreateClient(byte[] installer, string checksum) => new(new StubHttpMessageHandler((request, _) =>
    {
        if (request.RequestUri!.AbsoluteUri.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase))
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(checksum) };
        }

        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(installer) };
    }));

    private static string CreateTemporaryDirectory() => Path.Combine(Path.GetTempPath(), "InfoTech.Tests", Guid.NewGuid().ToString("N"));

    private static void DeleteDirectory(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
