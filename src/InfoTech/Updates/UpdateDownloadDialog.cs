using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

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

        var title = new Label
        {
            AutoSize = true,
            Location = new Point(20, 18),
            Text = $"InfoTech {FormatVersion(release.Version)}",
        };
        _status = new Label
        {
            AutoSize = false,
            Location = new Point(20, 48),
            Size = new Size(380, 20),
            Text = "Preparando download…",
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
        };
        _cancel.Click += (_, _) => CancelOrClose();

        Controls.Add(title);
        Controls.Add(_status);
        Controls.Add(_progress);
        Controls.Add(_cancel);
        Shown += async (_, _) => await DownloadAsync();
        FormClosed += (_, _) => _cancellation.Dispose();
    }

    public static bool Show(IWin32Window? owner, UpdateRelease release)
    {
        using var dialog = new UpdateDownloadDialog(release);
        return dialog.ShowDialog(owner) == DialogResult.OK;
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
            MessageBox.Show(this,
                "O instalador não foi aberto. Confira a conexão e tente novamente.",
                "Atualizações do InfoTech",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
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
