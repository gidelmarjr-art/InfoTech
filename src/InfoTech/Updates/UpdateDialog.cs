using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace InfoTech.Updates;

/// <summary>Apresenta o resultado da verificação de atualização com uma janela que acompanha o tema do app.</summary>
internal static class UpdateDialog
{
    public static async Task ShowAsync(IWin32Window? owner)
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        UpdateCheckResult result = await UpdateService.CheckAsync(cancellation.Token);
        Version current = UpdateService.GetCurrentVersion();

        if (result.Status == UpdateCheckStatus.Available && result.Release is UpdateRelease release)
        {
            ShowAvailable(owner, release);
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

        UpdatePromptDialog.ShowInfo(owner, text, icon == MessageBoxIcon.Warning);
    }

    public static void ShowAvailable(IWin32Window? owner, UpdateRelease release)
    {
        bool canDownload = release.Installer is not null && release.InstallerChecksum is not null;
        if (!UpdateAvailableDialog.Confirm(owner, release, canDownload ? "Baixar agora" : "Abrir Release"))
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

}
