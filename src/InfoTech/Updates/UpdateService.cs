using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace InfoTech.Updates;

/// <summary>
/// Consulta manualmente o feed público de Releases do InfoTech. O feed não consome a cota da API REST
/// do GitHub, portanto continua disponível em redes que compartilham endereço IP. Não há polling,
/// telemetria ou consulta automática no processo residente.
/// </summary>
internal static class UpdateService
{
    internal const string DownloadsPageUrl = "https://github.com/gidelmarjr-art/InfoTech/releases/latest";
    private const string ReleaseFeedUrl = "https://github.com/gidelmarjr-art/InfoTech/releases.atom";
    private const string ReleaseDownloadBaseUrl = "https://github.com/gidelmarjr-art/InfoTech/releases/download/";
    private const string FeedNotes = "Consulte a página da Release para ver as novidades e os arquivos disponíveis.";
    private static readonly HttpClient Client = CreateClient();

    public static Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken)
        => CheckAsync(Client, new Uri(ReleaseFeedUrl), cancellationToken);

    /// <summary>Ponto interno para a suíte de auditoria simular o feed sem acessar a rede.</summary>
    internal static async Task<UpdateCheckResult> CheckAsync(
        HttpClient client,
        Uri releaseFeedUrl,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, releaseFeedUrl);
            using HttpResponseMessage response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            XDocument document = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken).ConfigureAwait(false);
            if (!TryReadFeedRelease(document, out UpdateRelease? release))
            {
                return new UpdateCheckResult(UpdateCheckStatus.NoRelease, null);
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
        catch (System.Xml.XmlException)
        {
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }
    }

    public static Version GetCurrentVersion()
    {
        Version version = typeof(UpdateService).Assembly.GetName().Version ?? new Version(0, 0);
        return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
    }

    private static bool TryReadFeedRelease(XDocument document, out UpdateRelease? release)
    {
        release = null;
        XNamespace atom = "http://www.w3.org/2005/Atom";
        XElement? entry = document.Root?.Element(atom + "entry");
        string? identifier = entry?.Element(atom + "id")?.Value;
        int tagStart = identifier?.LastIndexOf('/') ?? -1;
        if (tagStart < 0)
        {
            return false;
        }

        string tag = identifier![(tagStart + 1)..];
        if (!TryParseVersion(tag, out Version version))
        {
            return false;
        }

        string releaseUrl = string.Empty;
        foreach (XElement link in entry!.Elements(atom + "link"))
        {
            if (string.Equals((string?)link.Attribute("rel"), "alternate", StringComparison.Ordinal)
                && Uri.TryCreate((string?)link.Attribute("href"), UriKind.Absolute, out Uri? uri)
                && IsInfoTechReleasePage(uri, tag))
            {
                releaseUrl = uri.ToString();
                break;
            }
        }

        if (string.IsNullOrEmpty(releaseUrl))
        {
            return false;
        }

        release = new UpdateRelease(version, FeedNotes, releaseUrl, CreateExpectedWindowsAssets(version, tag));
        return true;
    }

    private static IReadOnlyList<UpdateAsset> CreateExpectedWindowsAssets(Version version, string tag)
    {
        string versionText = $"{version.Major}.{version.Minor}.{version.Build}";
        string installerName = $"InfoTech-{versionText}-Setup.exe";
        Uri installerUrl = new(ReleaseDownloadBaseUrl + tag + "/" + installerName);
        Uri checksumUrl = new(installerUrl + ".sha256");
        return
        [
            new UpdateAsset(installerName, installerUrl, 0),
            new UpdateAsset(installerName + ".sha256", checksumUrl, 0),
        ];
    }

    private static bool IsInfoTechReleasePage(Uri uri, string tag) => uri.Scheme == Uri.UriSchemeHttps
        && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
        && string.Equals(uri.AbsolutePath, "/gidelmarjr-art/InfoTech/releases/tag/" + tag, StringComparison.Ordinal);

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("InfoTech/2.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/atom+xml");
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
