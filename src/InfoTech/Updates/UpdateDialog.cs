using System;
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

        (string text, MessageBoxIcon icon) = result.Status switch
        {
            UpdateCheckStatus.UpToDate =>
                ($"O InfoTech está atualizado (versão {current.Major}.{current.Minor}.{current.Build}).", MessageBoxIcon.Information),
            UpdateCheckStatus.Available =>
                ($"A versão {FormatVersion(result.LatestVersion)} está disponível.\n\nO download e a instalação pelo app serão adicionados em uma próxima atualização.",
                    MessageBoxIcon.Information),
            UpdateCheckStatus.NoRelease =>
                ("Ainda não há uma Release publicada do InfoTech no GitHub.", MessageBoxIcon.Information),
            _ =>
                ("Não foi possível verificar atualizações. Confira sua conexão e tente novamente.", MessageBoxIcon.Warning),
        };

        MessageBox.Show(owner, text, "Atualizações do InfoTech", MessageBoxButtons.OK, icon);
    }

    private static string FormatVersion(Version? version) => version is null
        ? "nova"
        : $"{version.Major}.{version.Minor}.{version.Build}";
}
