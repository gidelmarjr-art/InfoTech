using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorDesempenho;

/// <summary>
/// Ícone da bandeja e menu de contexto (RF-06). O mesmo menu aparece ao clicar com o
/// botão direito no widget. Fase 4: escolher métricas, iniciar com o Windows, reiniciar como administrador.
/// </summary>
internal sealed class TrayController : IDisposable
{
    private readonly OverlayForm _overlay;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _showItem;
    private readonly ToolStripMenuItem _lockItem;
    private readonly NotifyIcon _icon;

    public TrayController(OverlayForm overlay)
    {
        _overlay = overlay;

        _showItem = new ToolStripMenuItem("Mostrar widget", null, (_, _) => ToggleOverlay());
        _lockItem = new ToolStripMenuItem("Travar posição", null, (_, _) => _overlay.Locked = !_overlay.Locked);

        _menu = new ContextMenuStrip();
        _menu.Items.Add(_showItem);
        _menu.Items.Add(_lockItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("Configurar…", null, (_, _) => OpenSettings()));
        _menu.Items.Add(new ToolStripSeparator());

        // D-05: o app abre sem administrador; a elevação é opcional e libera a temperatura da CPU.
        if (!Program.IsElevated)
        {
            _menu.Items.Add(new ToolStripMenuItem("Reiniciar como administrador", null, (_, _) => RestartElevated()));
            _menu.Items.Add(new ToolStripSeparator());
        }

        _menu.Items.Add(new ToolStripMenuItem("Sair", null, (_, _) => _overlay.Close()));
        _menu.Opening += OnMenuOpening;

        _icon = new NotifyIcon
        {
            // Ícone provisório; o ícone próprio entra na Fase 6.
            Icon = SystemIcons.Application,
            Text = "Monitor de Desempenho",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _icon.MouseClick += OnIconMouseClick;

        _overlay.ContextMenuStrip = _menu;
    }

    public void Dispose()
    {
        _icon.MouseClick -= OnIconMouseClick;
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }

    private void OnMenuOpening(object? sender, CancelEventArgs e)
    {
        _showItem.Checked = _overlay.Visible;
        _lockItem.Checked = _overlay.Locked;
    }

    private void OnIconMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ToggleOverlay();
        }
    }

    private void ToggleOverlay() => _overlay.Visible = !_overlay.Visible;

    /// <summary>
    /// Relança o app com elevação (UAC). Se o usuário cancelar, nada muda. Se aceitar, este processo
    /// fecha e o novo espera ele sair para assumir a instância única.
    /// </summary>
    private void RestartElevated()
    {
        string? exePath = Environment.ProcessPath;
        if (exePath is null)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(exePath, Program.ElevatedRestartArgument)
            {
                UseShellExecute = true,
                Verb = "runas",
            })?.Dispose();
        }
        catch (Win32Exception)
        {
            // O usuário cancelou o aviso do UAC: continua sem administrador.
            return;
        }

        _overlay.Close();
    }

    /// <summary>Abre a janela de personalização em outro processo (decisão D-07).</summary>
    private static void OpenSettings()
    {
        string? exePath = Environment.ProcessPath;
        if (exePath is null)
        {
            return;
        }

        try
        {
            // Só dispara o processo; o objeto Process não é mantido.
            Process.Start(new ProcessStartInfo(exePath, Program.SettingsArgument)
            {
                UseShellExecute = false,
            })?.Dispose();
        }
        catch (Win32Exception)
        {
            // Não foi possível iniciar o processo; o widget continua funcionando.
        }
    }
}
