using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using InfoTech.Native;
using InfoTech.SettingsWindow;

namespace InfoTech.Updates;

/// <summary>Janela curta de progresso para o download manual, com cancelamento explícito.</summary>
internal sealed class UpdateDownloadDialog : Form
{
    private readonly UpdateRelease _release;
    private readonly Label _status;
    private readonly ProgressBar _progress;
    private readonly Button _cancel;
    private readonly CancellationTokenSource _cancellation = new();
    private bool _finished;

    private UpdateDownloadDialog(UpdateRelease release)
    {
        _release = release;
        Text = "Baixar atualização — InfoTech";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 132);
        Font = SettingsTheme.Body;
        BackColor = SettingsTheme.Window;
        ForeColor = SettingsTheme.Text;

        var title = new Label
        {
            AutoSize = true,
            Location = new Point(20, 18),
            Text = $"InfoTech {FormatVersion(release.Version)}",
            Font = SettingsTheme.Section,
            ForeColor = SettingsTheme.Text,
        };
        _status = new Label
        {
            AutoSize = false,
            Location = new Point(20, 48),
            Size = new Size(380, 20),
            Text = "Preparando download…",
            Font = SettingsTheme.Body,
            ForeColor = SettingsTheme.SubText,
        };
        _progress = new ProgressBar
        {
            Location = new Point(20, 76),
            Size = new Size(380, 18),
            Minimum = 0,
            Maximum = 1000,
        };
        _cancel = new Button
        {
            Text = "Cancelar",
            Location = new Point(320, 102),
            Size = new Size(80, 26),
            FlatStyle = FlatStyle.Flat,
            BackColor = SettingsTheme.Card,
            ForeColor = SettingsTheme.Text,
            Cursor = Cursors.Hand,
        };
        _cancel.FlatAppearance.BorderColor = SettingsTheme.CardBorder;
        _cancel.AccessibleName = "Cancelar download";
        _cancel.AccessibleDescription = "Cancela o download da atualização. Pressione Esc para cancelar.";
        _cancel.Click += (_, _) => CancelOrClose();

        Controls.Add(title);
        Controls.Add(_status);
        Controls.Add(_progress);
        Controls.Add(_cancel);
        CancelButton = _cancel;
        Shown += async (_, _) => await DownloadAsync();
        FormClosed += (_, _) => _cancellation.Dispose();
    }

    public static bool Show(IWin32Window? owner, UpdateRelease release)
    {
        using var dialog = new UpdateDownloadDialog(release);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = SettingsTheme.IsDark ? 1 : 0;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
    }

    private async Task DownloadAsync()
    {
        var progress = new Progress<UpdateDownloadProgress>(UpdateProgress);
        try
        {
            await UpdateDownloader.DownloadAndStartAsync(_release, progress, _cancellation.Token);
            _finished = true;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
        {
            FinishWithoutInstaller("Download cancelado.");
        }
        catch (Exception)
        {
            FinishWithoutInstaller("Não foi possível baixar a atualização.");
            UpdatePromptDialog.ShowInfo(this,
                "O instalador não foi aberto. Confira a conexão e tente novamente.",
                warning: true);
        }
    }

    private void UpdateProgress(UpdateDownloadProgress progress)
    {
        _status.Text = progress.Status;
        if (progress.Total > 0)
        {
            long value = Math.Min(progress.Downloaded * _progress.Maximum / progress.Total, _progress.Maximum);
            _progress.Value = (int)value;
        }
        else
        {
            _progress.Style = ProgressBarStyle.Marquee;
        }
    }

    private void CancelOrClose()
    {
        if (_finished)
        {
            Close();
            return;
        }

        _cancel.Enabled = false;
        _status.Text = "Cancelando download…";
        _cancellation.Cancel();
    }

    private void FinishWithoutInstaller(string status)
    {
        _finished = true;
        _status.Text = status;
        _cancel.Text = "Fechar";
        _cancel.Enabled = true;
        _progress.Style = ProgressBarStyle.Continuous;
    }

    private static string FormatVersion(Version version) => $"{version.Major}.{version.Minor}.{version.Build}";
}
