using System;
using System.Buffers;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace InfoTech.Updates;

/// <summary>
/// Baixa sob pedido o instalador publicado na Release e só o executa após conferir o SHA-256
/// disponibilizado junto dele. Não fica ativo fora do fluxo manual de atualização.
/// </summary>
internal static class UpdateDownloader
{
    private const int BufferSize = 64 * 1024;
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(10) };

    public static async Task DownloadAndStartAsync(
        UpdateRelease release,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken)
        => await DownloadAndStartAsync(
            release,
            progress,
            cancellationToken,
            Client,
            static version => Path.Combine(Path.GetTempPath(), "InfoTech", "Updates", version.ToString()),
            StartInstaller).ConfigureAwait(false);

    /// <summary>Ponto interno para auditar download, hash e cancelamento sem abrir processos reais.</summary>
    internal static async Task DownloadAndStartAsync(
        UpdateRelease release,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken,
        HttpClient client,
        Func<Version, string> destinationDirectory,
        Action<string> startInstaller)
    {
        UpdateAsset? installer = release.Installer;
        UpdateAsset? checksum = release.InstallerChecksum;
        if (installer is null || checksum is null)
        {
            throw new InvalidOperationException("Esta Release não oferece um instalador com verificação de integridade.");
        }

        string fileName = Path.GetFileName(installer.Name);
        if (!string.Equals(fileName, installer.Name, StringComparison.Ordinal))
        {
            throw new InvalidDataException("O nome do instalador publicado é inválido.");
        }

        progress?.Report(new UpdateDownloadProgress(0, installer.Size, "Baixando verificação de integridade…"));
        string expectedHash = await DownloadChecksumAsync(client, checksum, cancellationToken).ConfigureAwait(false);
        string directory = destinationDirectory(release.Version);
        Directory.CreateDirectory(directory);
        string destination = Path.Combine(directory, fileName);

        try
        {
            string actualHash = await DownloadInstallerAsync(client, installer, destination, progress, cancellationToken).ConfigureAwait(false);
            if (!string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("A verificação de integridade falhou. O instalador não será aberto.");
            }

            progress?.Report(new UpdateDownloadProgress(installer.Size, installer.Size, "Abrindo o instalador…"));
            startInstaller(destination);
        }
        catch
        {
            TryDelete(destination);
            throw;
        }
    }

    private static async Task<string> DownloadChecksumAsync(HttpClient client, UpdateAsset checksum, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetAsync(checksum.DownloadUrl, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        string text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        string[] parts = text.Trim().Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            throw new InvalidDataException("O arquivo de verificação da Release está vazio.");
        }

        string value = parts[0];
        if (value.Length != 64 || !IsHex(value))
        {
            throw new InvalidDataException("O arquivo de verificação da Release é inválido.");
        }

        return value;
    }

    private static async Task<string> DownloadInstallerAsync(
        HttpClient client,
        UpdateAsset installer,
        string destination,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetAsync(
            installer.DownloadUrl,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        long total = response.Content.Headers.ContentLength ?? installer.Size;
        long downloaded = 0;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        try
        {
            await using Stream input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using var output = new FileStream(
                destination,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            using SHA256 hash = SHA256.Create();

            while (true)
            {
                int read = await input.ReadAsync(buffer.AsMemory(0, BufferSize), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                hash.TransformBlock(buffer, 0, read, null, 0);
                downloaded += read;
                progress?.Report(new UpdateDownloadProgress(downloaded, total, "Baixando atualização…"));
            }

            hash.TransformFinalBlock([], 0, 0);
            return Convert.ToHexString(hash.Hash!);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static bool IsHex(string value)
    {
        foreach (char character in value)
        {
            if (!Uri.IsHexDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // O arquivo temporário é descartável; uma falha de limpeza não impede informar o erro real.
        }
        catch (UnauthorizedAccessException)
        {
            // Mesmo motivo: não há dado de usuário nesse caminho temporário.
        }
    }

    private static void StartInstaller(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}

internal readonly struct UpdateDownloadProgress
{
    public UpdateDownloadProgress(long downloaded, long total, string status)
    {
        Downloaded = downloaded;
        Total = total;
        Status = status;
    }

    public long Downloaded { get; }

    public long Total { get; }

    public string Status { get; }
}
