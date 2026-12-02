using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace InfoTech.Updates;

/// <summary>
/// Consulta manualmente a última Release pública do InfoTech. Não há verificação automática, polling
/// ou telemetria: este serviço só é chamado após uma ação explícita do usuário.
/// </summary>
internal static class UpdateService
{
    private const string LatestReleaseUrl = "https://api.github.com/repos/gidelmarjr-art/InfoTech/releases/latest";
    private static readonly HttpClient Client = CreateClient();

    public static async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseUrl);
            using HttpResponseMessage response = await Client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return new UpdateCheckResult(UpdateCheckStatus.NoRelease, null);
            }

            if (!response.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using JsonDocument release = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!release.RootElement.TryGetProperty("tag_name", out JsonElement tagElement)
                || !TryParseVersion(tagElement.GetString(), out Version latest))
            {
                return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
            }

            Version current = GetCurrentVersion();
            return new UpdateCheckResult(latest > current ? UpdateCheckStatus.Available : UpdateCheckStatus.UpToDate, latest);
        }
        catch (HttpRequestException)
        {
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }
        catch (TaskCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }
        catch (JsonException)
        {
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }
    }

    public static Version GetCurrentVersion()
    {
        Version version = typeof(UpdateService).Assembly.GetName().Version ?? new Version(0, 0);
        return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("InfoTech/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    private static bool TryParseVersion(string? tag, out Version version)
    {
        if (!string.IsNullOrWhiteSpace(tag) && tag.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            tag = tag[1..];
        }

        return Version.TryParse(tag, out version!);
    }
}

internal enum UpdateCheckStatus
{
    UpToDate,
    Available,
    NoRelease,
    Failed,
}

internal readonly struct UpdateCheckResult
{
    public UpdateCheckResult(UpdateCheckStatus status, Version? latestVersion)
    {
        Status = status;
        LatestVersion = latestVersion;
    }

    public UpdateCheckStatus Status { get; }

    public Version? LatestVersion { get; }
}
