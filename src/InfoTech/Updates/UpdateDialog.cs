using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace InfoTech.Updates;

/// <summary>Apresenta o resultado da verificação manual de atualização em uma caixa nativa do Windows.</summary>
internal static class UpdateDialog
{
    public static async Task ShowAsync(IWin32Window? owner)
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        UpdateCheckResult result = await UpdateService.CheckAsync(cancellation.Token);
        Version current = UpdateService.GetCurrentVersion();

        if (result.Status == UpdateCheckStatus.Available && result.Release is UpdateRelease release)
        {
            ShowAvailableUpdate(owner, release);
            return;
        }

        (string text, MessageBoxIcon icon) = result.Status switch
        {
            UpdateCheckStatus.UpToDate =>
                ($"O InfoTech está atualizado (versão {current.Major}.{current.Minor}.{current.Build}).", MessageBoxIcon.Information),
            UpdateCheckStatus.NoRelease =>
                ("Ainda não há uma Release publicada do InfoTech no GitHub.", MessageBoxIcon.Information),
            _ =>
                ("Não foi possível verificar atualizações. Confira sua conexão e tente novamente.", MessageBoxIcon.Warning),
        };

        MessageBox.Show(owner, text, "Atualizações do InfoTech", MessageBoxButtons.OK, icon);
    }

    private static void ShowAvailableUpdate(IWin32Window? owner, UpdateRelease release)
    {
        bool canDownload = release.Installer is not null && release.InstallerChecksum is not null;
        string details = string.IsNullOrWhiteSpace(release.Notes) ? string.Empty : $"\n\nNovidades:\n{TrimNotes(release.Notes)}";
        string text = canDownload
            ? $"A versão {FormatVersion(release.Version)} está disponível.{details}\n\nDeseja baixar o instalador agora? O arquivo será conferido antes de ser aberto."
            : $"A versão {FormatVersion(release.Version)} está disponível.{details}\n\nEsta Release ainda não inclui o instalador com verificação de integridade. Deseja abrir a página oficial da Release?";

        DialogResult choice = MessageBox.Show(owner, text, "Atualizações do InfoTech", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (choice != DialogResult.Yes)
        {
            return;
        }

        if (canDownload)
        {
            UpdateDownloadDialog.Show(owner, release);
        }
        else if (Uri.TryCreate(release.ReleaseUrl, UriKind.Absolute, out Uri? releaseUrl)
            && string.Equals(releaseUrl.Host, "github.com", StringComparison.OrdinalIgnoreCase))
        {
            Process.Start(new ProcessStartInfo(releaseUrl.ToString()) { UseShellExecute = true });
        }
    }

    private static string TrimNotes(string notes) => notes.Length <= 700 ? notes : notes[..700] + "…";

    private static string FormatVersion(Version? version) => version is null
        ? "nova"
        : $"{version.Major}.{version.Minor}.{version.Build}";
}
