using System;
using System.Collections.Generic;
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
        => await CheckAsync(Client, new Uri(LatestReleaseUrl), cancellationToken).ConfigureAwait(false);

    /// <summary>Ponto interno para a suíte de auditoria simular a resposta da API sem acessar a rede.</summary>
    internal static async Task<UpdateCheckResult> CheckAsync(
        HttpClient client,
        Uri latestReleaseUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, latestReleaseUrl);
            using HttpResponseMessage response = await client.SendAsync(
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
            using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!TryReadRelease(document.RootElement, out UpdateRelease? release))
            {
                return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
            }

            Version current = GetCurrentVersion();
            return new UpdateCheckResult(release!.Version > current ? UpdateCheckStatus.Available : UpdateCheckStatus.UpToDate, release);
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

    private static bool TryReadRelease(JsonElement root, out UpdateRelease? release)
    {
        release = null;
        if (!root.TryGetProperty("tag_name", out JsonElement tagElement)
            || !TryParseVersion(tagElement.GetString(), out Version version))
        {
            return false;
        }

        string notes = root.TryGetProperty("body", out JsonElement notesElement) ? notesElement.GetString() ?? string.Empty : string.Empty;
        string releaseUrl = root.TryGetProperty("html_url", out JsonElement urlElement) ? urlElement.GetString() ?? string.Empty : string.Empty;
        var assets = new List<UpdateAsset>();
        if (root.TryGetProperty("assets", out JsonElement assetsElement) && assetsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement asset in assetsElement.EnumerateArray())
            {
                string? name = asset.TryGetProperty("name", out JsonElement nameElement) ? nameElement.GetString() : null;
                string? downloadUrl = asset.TryGetProperty("browser_download_url", out JsonElement downloadElement)
                    ? downloadElement.GetString()
                    : null;
                long size = asset.TryGetProperty("size", out JsonElement sizeElement) && sizeElement.TryGetInt64(out long value) ? value : 0;
                if (!string.IsNullOrWhiteSpace(name) && Uri.TryCreate(downloadUrl, UriKind.Absolute, out Uri? uri) && IsGitHubDownload(uri))
                {
                    assets.Add(new UpdateAsset(name, uri, size));
                }
            }
        }

        release = new UpdateRelease(version, notes, releaseUrl, assets);
        return true;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("InfoTech/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    private static bool IsGitHubDownload(Uri uri) => uri.Scheme == Uri.UriSchemeHttps
        && (string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase));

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

internal sealed class UpdateRelease
{
    public UpdateRelease(Version version, string notes, string releaseUrl, IReadOnlyList<UpdateAsset> assets)
    {
        Version = version;
        Notes = notes;
        ReleaseUrl = releaseUrl;
        Assets = assets;
    }

    public Version Version { get; }

    public string Notes { get; }

    public string ReleaseUrl { get; }

    public IReadOnlyList<UpdateAsset> Assets { get; }

    public UpdateAsset? Installer => FindAsset("-Setup.exe");

    public UpdateAsset? InstallerChecksum => Installer is UpdateAsset installer
        ? FindAsset(installer.Name + ".sha256")
        : null;

    private UpdateAsset? FindAsset(string suffix)
    {
        foreach (UpdateAsset asset in Assets)
        {
            if (asset.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return asset;
            }
        }

        return null;
    }
}

internal sealed class UpdateAsset
{
    public UpdateAsset(string name, Uri downloadUrl, long size)
    {
        Name = name;
        DownloadUrl = downloadUrl;
        Size = size;
    }

    public string Name { get; }

    public Uri DownloadUrl { get; }

    public long Size { get; }
}

internal readonly struct UpdateCheckResult
{
    public UpdateCheckResult(UpdateCheckStatus status, UpdateRelease? release)
    {
        Status = status;
        Release = release;
    }

    public UpdateCheckStatus Status { get; }

    public UpdateRelease? Release { get; }

    public Version? LatestVersion => Release?.Version;
}
