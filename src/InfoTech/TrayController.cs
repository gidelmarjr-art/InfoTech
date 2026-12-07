using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using InfoTech.Native;
using InfoTech.Alerts;
using InfoTech.History;
using InfoTech.Settings;
using InfoTech.SettingsWindow;
using InfoTech.Ui;
using InfoTech.Updates;

namespace InfoTech;

/// <summary>
/// Ícone da bandeja e menu de contexto (RF-06), no estilo escuro do Windows 11. O mesmo menu aparece
/// ao clicar com o botão direito no widget.
/// </summary>
internal sealed class TrayController : IDisposable
{
    private readonly OverlayForm _overlay;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _showItem;
    private readonly ToolStripMenuItem _lockItem;
    private readonly ToolStripMenuItem _clickThroughItem;
    private readonly ToolStripMenuItem _topMostItem;
    private readonly ToolStripMenuItem _profilesItem;
    private readonly ToolStripMenuItem _appearanceItem;
    private readonly NotifyIcon _icon;
    private readonly Icon _appIcon;

    public TrayController(OverlayForm overlay)
    {
        _overlay = overlay;

        _showItem = CreateItem("Ocultar widget", FluentIcons.Hide, ToggleOverlay);
        _lockItem = CreateItem("Travar posição", FluentIcons.Lock, () => _overlay.Locked = !_overlay.Locked);
        _clickThroughItem = CreateItem("Ignorar o mouse", FluentIcons.Mouse, () => _overlay.ClickThrough = !_overlay.ClickThrough);
        _topMostItem = CreateItem("Sempre visível", FluentIcons.Pin, () => _overlay.AlwaysOnTop = !_overlay.AlwaysOnTop);
        _profilesItem = new ToolStripMenuItem("Perfil")
        {
            Tag = FluentIcons.Monitor,
            Padding = new Padding(36, 5, 12, 5),
            DropDownDirection = ToolStripDropDownDirection.Right,
        };
        _profilesItem.DropDownOpening += OnProfilesDropDownOpening;
        _appearanceItem = new ToolStripMenuItem("Aparência rápida")
        {
            Tag = FluentIcons.Color,
            Padding = new Padding(36, 5, 12, 5),
            DropDownDirection = ToolStripDropDownDirection.Right,
        };
        _appearanceItem.DropDownOpening += (_, _) => UpdateAppearanceMenu();

        _menu = new ContextMenuStrip
        {
            Renderer = new FluentMenuRenderer(),
            // O renderer reserva a coluna dos ícones; a margem padrão mudava a posição do texto
            // dependendo de onde o mesmo menu era aberto.
            ShowImageMargin = false,
            ShowCheckMargin = false,
            ImageScalingSize = new Size(24, 24),
            BackColor = FluentMenuRenderer.Background,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f),
            Padding = new Padding(2, 6, 2, 6),
        };

        _menu.Items.Add(_showItem);
        _menu.Items.Add(_lockItem);
        _menu.Items.Add(_clickThroughItem);
        _menu.Items.Add(_topMostItem);
        _menu.Items.Add(_profilesItem);
        _menu.Items.Add(_appearanceItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(CreateItem("Histórico recente", FluentIcons.Chart, ShowHistorySummary));
        _menu.Items.Add(CreateItem("Configurações", FluentIcons.Settings, OpenSettings));
        _menu.Items.Add(CreateItem("Verificar atualizações…", FluentIcons.Update, CheckForUpdates));

        // D-05: o app abre sem administrador; a elevação é opcional e libera a temperatura da CPU.
        if (!Program.IsElevated)
        {
            _menu.Items.Add(CreateItem("Reiniciar como administrador", FluentIcons.Admin, RestartElevated));
        }

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(CreateItem("Sair", FluentIcons.Power, ExitApplication));
        _menu.Opening += OnMenuOpening;
        _menu.Closed += OnMenuClosed;
        _menu.HandleCreated += OnMenuHandleCreated;

        // Logo do app no tamanho dos ícones pequenos (bandeja), conforme o DPI.
        _appIcon = AppIcon.Load(SystemInformation.SmallIconSize);

        _icon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "InfoTech",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _icon.MouseClick += OnIconMouseClick;
        _icon.MouseDown += OnIconMouseDown;

        _overlay.ContextMenuStrip = _menu;
        _overlay.SetTemperatureAlertSink(ShowTemperatureAlert);
        _overlay.SetHistoryDialogRequestSink(ShowHistorySummary);
        _overlay.VisibleChanged += OnOverlayVisibleChanged;
    }

    public void Dispose()
    {
        _menu.Closed -= OnMenuClosed;
        _profilesItem.DropDownOpening -= OnProfilesDropDownOpening;
        _appearanceItem.DropDownOpening -= (_, _) => UpdateAppearanceMenu();
        _icon.MouseClick -= OnIconMouseClick;
        _icon.MouseDown -= OnIconMouseDown;
        _overlay.SetTemperatureAlertSink(null);
        _overlay.SetHistoryDialogRequestSink(null);
        _overlay.VisibleChanged -= OnOverlayVisibleChanged;
        _icon.Visible = false;
        _icon.Dispose();
        _appIcon.Dispose();
        _menu.Renderer = null;
        _menu.Dispose();
    }

    private static ToolStripMenuItem CreateItem(string text, string glyph, Action onClick) =>
        new(text, null, (_, _) => onClick())
        {
            Tag = glyph,
            // Altura parecida com a dos menus do Windows 11.
            // Reserva uma coluna fixa: ícone à esquerda e texto alinhado em todos os itens.
            Padding = new Padding(36, 5, 12, 5),
        };

    private void OnMenuHandleCreated(object? sender, EventArgs e)
    {
        // Cantos arredondados e borda discreta, como os menus do Windows 11.
        int corner = NativeMethods.DWMWCP_ROUND;
        NativeMethods.DwmSetWindowAttribute(_menu.Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

        Color border = FluentMenuRenderer.Border;
        int colorRef = border.R | (border.G << 8) | (border.B << 16);
        NativeMethods.DwmSetWindowAttribute(_menu.Handle, NativeMethods.DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
    }

    private void OnMenuOpening(object? sender, CancelEventArgs e)
    {
        _overlay.SetContextMenuOpen(true);

        // Texto e ícone dizem o que o clique vai fazer (em vez de uma marca que confundia).
        bool visible = _overlay.Visible;
        _showItem.Text = visible ? "Ocultar widget" : "Mostrar widget";
        _showItem.Tag = visible ? FluentIcons.Hide : FluentIcons.View;
        _lockItem.Checked = _overlay.Locked;
        _clickThroughItem.Checked = _overlay.ClickThrough;
        _topMostItem.Checked = _overlay.AlwaysOnTop;
        UpdateProfilesMenu();
        UpdateAppearanceMenu();
    }

    private void OnMenuClosed(object? sender, ToolStripDropDownClosedEventArgs e) => _overlay.SetContextMenuOpen(false);

    private void OnIconMouseClick(object? sender, MouseEventArgs e)
    {
        // Clique esquerdo no ícone (inclusive em "ícones ocultos") só MOSTRA o widget; nunca esconde.
        // Antes alternava, e um clique com o widget já visível o escondia sem querer.
        if (e.Button == MouseButtons.Left)
        {
            _overlay.ShowWidget();
        }
    }

    private void OnIconMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            // Fecha o menu que pode estar aberto sobre o widget antes de o NotifyIcon abri-lo na bandeja.
            _menu.Close();
        }
    }

    private void OnOverlayVisibleChanged(object? sender, EventArgs e)
    {
        _icon.Text = _overlay.Visible
            ? "InfoTech"
            : "InfoTech (oculto, clique para mostrar)";
    }

    /// <summary>Mostra o alerta pelo ícone já existente, sem inicializar outro componente residente.</summary>
    private void ShowTemperatureAlert(TemperatureAlert alert)
    {
        string message = $"{alert.Sensors} atingiu {alert.TemperatureCelsius:0} °C " +
            $"(limite: {alert.ThresholdCelsius} °C).";

        // Define os campos antes de exibir: isso também mantém o último aviso acessível para o Shell
        // quando o Windows decide a duração conforme as opções de acessibilidade do usuário.
        _icon.BalloonTipTitle = "Temperatura alta — InfoTech";
        _icon.BalloonTipText = message;
        _icon.BalloonTipIcon = ToolTipIcon.Warning;
        _icon.ShowBalloonTip(10_000);
    }

    private void ToggleOverlay()
    {
        if (_overlay.Visible)
        {
            _overlay.HideWidget();
        }
        else
        {
            _overlay.ShowWidget();
        }
    }

    /// <summary>Abre um resumo temporário das amostras mantidas somente no processo do widget.</summary>
    private void ShowHistorySummary()
    {
        _menu.Close(ToolStripDropDownCloseReason.ItemClicked);
        _overlay.SetTemporaryDialogOpen(true);
        try
        {
            HistorySummaryDialog.Show(_overlay);
        }
        finally
        {
            _overlay.SetTemporaryDialogOpen(false);
        }
    }

    private void UpdateProfilesMenu()
    {
        _profilesItem.DropDownItems.Clear();
        AppSettings settings = SettingsStore.Load();
        foreach (DisplayProfile profile in settings.DisplayProfiles)
        {
            string name = profile.Name;
            var item = new ToolStripMenuItem(name, null, (_, _) => SelectDisplayProfile(name))
            {
                Checked = name == settings.ActiveDisplayProfile,
            };
            _profilesItem.DropDownItems.Add(item);
        }
    }

    private void UpdateAppearanceMenu()
    {
        _appearanceItem.DropDownItems.Clear();
        AddAppearanceGroup("Tema", [("Conforme o sistema", "system"), ("Escuro", "dark"), ("Claro", "light")], _overlay.AppearanceTheme,
            value => _overlay.UpdateAppearance(settings => settings.Theme = value));
        _appearanceItem.DropDownItems.Add(new ToolStripSeparator());
        AddAppearanceGroup("Opacidade", [("100%", "1"), ("85%", "0.85"), ("70%", "0.70")], _overlay.AppearanceOpacity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            value => _overlay.UpdateAppearance(settings => settings.Opacity = double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
        _appearanceItem.DropDownItems.Add(new ToolStripSeparator());
        AddAppearanceGroup("Layout", [("Horizontal", "horizontal"), ("Vertical", "vertical")], _overlay.AppearanceLayout,
            value => _overlay.UpdateAppearance(settings => settings.Layout = value));
    }

    private void AddAppearanceGroup(string name, (string Text, string Value)[] choices, string current, Action<string> select)
    {
        var group = new ToolStripMenuItem(name);
        foreach ((string text, string value) in choices)
        {
            string selected = value;
            group.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => select(selected)) { Checked = selected == current });
        }
        _appearanceItem.DropDownItems.Add(group);
    }

    /// <summary>Atualiza o submenu nativo imediatamente antes de ele ser mostrado.</summary>
    private void OnProfilesDropDownOpening(object? sender, EventArgs e)
    {
        UpdateProfilesMenu();
    }

    /// <summary>Aplica o perfil tanto pelo menu da bandeja quanto pelo menu do widget.</summary>
    private void SelectDisplayProfile(string name)
    {
        if (_overlay.SelectDisplayProfile(name))
        {
            // O ContextMenuStrip compartilhado deve encerrar por completo depois da escolha.
            // Isso atualiza imediatamente seu estado e evita um submenu órfão na próxima abertura.
            _menu.Close(ToolStripDropDownCloseReason.ItemClicked);
        }
    }

    /// <summary>Fecha também o painel em processo separado antes de encerrar o widget.</summary>
    private void ExitApplication()
    {
        nint settingsWindow = NativeMethods.FindWindow(null, SettingsForm.WindowTitle);
        if (settingsWindow != 0)
        {
            // WM_CLOSE percorre o fechamento normal do formulário, incluindo a gravação pendente.
            NativeMethods.SendMessage(settingsWindow, NativeMethods.WM_CLOSE, 0, 0);
        }

        _overlay.Close();
    }

    /// <summary>Consulta a última Release só após o usuário pedir; nunca há verificação em segundo plano.</summary>
    private async void CheckForUpdates()
    {
        await UpdateDialog.ShowAsync(_overlay);
    }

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
