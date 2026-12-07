using System;
using System.Drawing;
using System.Windows.Forms;
using InfoTech.Settings;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>Comportamento: sempre visível, travar, ignorar o mouse, iniciar com o Windows, intervalo, unidade e alerta (RF-15).</summary>
internal sealed class BehaviorPage : SettingsPage
{
    private static readonly int[] Intervals = [1000, 2000, 3000, 5000];
    private static readonly string[] GlobalShortcuts = ["Ctrl+Alt+I", "Ctrl+Shift+I", "Alt+Shift+I", "Ctrl+Alt+M", "Ctrl+Alt+H"];

    private readonly AppSettings _s;
    private readonly ToggleSwitch _startupToggle;
    private readonly ToggleSwitch _elevatedToggle;
    private readonly SettingsCard _startupCard;
    private readonly SettingsCard _elevatedCard;
    private bool _syncing;

    public BehaviorPage(SettingsSession session)
        : base("Comportamento", session)
    {
        AppSettings s = session.Settings;
        _s = s;

        AddSection("Janela");
        AddCard(FluentIcons.Pin, "Sempre visível", "Acima de outros apps e da barra de tarefas",
            CreateToggle(s.AlwaysOnTop, on => s.AlwaysOnTop = on));

        AddCard(FluentIcons.Lock, "Travar posição", "Impede arrastar o widget sem querer",
            CreateToggle(s.Locked, on => s.Locked = on));

        AddCard(FluentIcons.Pin, "Fixação inteligente de posição",
            "Encaixa perto dos cantos e mantém a posição relativa ao monitor após mudar tela ou resolução.",
            CreateToggle(s.SmartPositioningEnabled, on => s.SmartPositioningEnabled = on));

        AddCard(FluentIcons.Mouse, "Ignorar o mouse", "Visível, mas o clique atravessa (menu só pela bandeja)",
            CreateToggle(s.IsClickThrough, on => s.ClickThrough = on));
        AddCard(FluentIcons.Focus, "Modo foco para tela cheia", "Oculta o widget ao entrar em tela cheia e restaura ao sair.",
            CreateToggle(s.FocusModeEnabled, on => s.FocusModeEnabled = on));

        AddSection("Inicialização");
        _startupToggle = CreateToggle(s.StartWithWindows, OnStartupChanged);
        _startupCard = AddCard(FluentIcons.Startup, "Iniciar com o Windows", "Abre o widget ao entrar na sua conta", _startupToggle);

        _elevatedToggle = CreateToggle(s.StartElevated, OnElevatedChanged);
        _elevatedCard = AddCard(FluentIcons.Admin, "Iniciar como administrador",
            "Temperatura da CPU desde o início (pede confirmação)", _elevatedToggle);

        AddSection("Leituras");
        int intervalIndex = Array.IndexOf(Intervals, s.UpdateIntervalMs);
        AddCard(FluentIcons.Clock, "Intervalo de atualização", "Intervalos maiores gastam ainda menos processador",
            CreateCombo(["1 segundo", "2 segundos", "3 segundos", "5 segundos"], intervalIndex < 0 ? 0 : intervalIndex,
                i => s.UpdateIntervalMs = Intervals[i], width: 160));
        AddCard(FluentIcons.Opacity, "Modo economia", "Usa pelo menos 3 segundos na bateria; oculto, o widget continua sem leituras.",
            CreateToggle(s.EconomyModeEnabled, on => s.EconomyModeEnabled = on));

        AddCard(FluentIcons.Thermometer, "Unidade de temperatura", null,
            CreateCombo(["Celsius (°C)", "Fahrenheit (°F)"], s.TemperatureUnit == "F" ? 1 : 0,
                i => s.TemperatureUnit = i == 1 ? "F" : "C", width: 160));

        AddCard(FluentIcons.Warning, "Alerta de temperatura", "Temperaturas a partir deste valor ficam em vermelho",
            CreateWarnThreshold(s));

        AddSection("Atalho global");
        AddCard(FluentIcons.Keyboard, "Mostrar ou ocultar widget", $"{FormatShortcut(s)} · funciona mesmo com outro aplicativo em foco.",
            CreateToggle(s.GlobalShortcutEnabled, on => s.GlobalShortcutEnabled = on));
        int shortcutIndex = Array.IndexOf(GlobalShortcuts, s.GlobalShortcut);
        AddCard(FluentIcons.Keyboard, "Combinação", "Escolha uma combinação reservada para o InfoTech.",
            CreateCombo(["Ctrl + Alt + I", "Ctrl + Shift + I", "Alt + Shift + I", "Ctrl + Alt + M", "Ctrl + Alt + H"], shortcutIndex < 0 ? 0 : shortcutIndex,
                index => s.GlobalShortcut = GlobalShortcuts[index], width: 190));

        AddSection("Notificações");
        AddCard(
            FluentIcons.Warning,
            "Notificações de temperatura",
            "Avisa pelo Windows quando CPU ou GPU atingir o limite. Requer a métrica de temperatura ligada.",
            CreateToggle(s.Alerts.TemperatureNotificationsEnabled, on => s.Alerts.TemperatureNotificationsEnabled = on));

    }

    private static string FormatShortcut(AppSettings settings) =>
        GlobalShortcutCombination.TryParse(settings.GlobalShortcut, out GlobalShortcutCombination shortcut) ? shortcut.DisplayText : GlobalShortcutCombination.Default().DisplayText;

    private void OnStartupChanged(bool on)
    {
        if (_syncing)
        {
            return;
        }

        // Desligar a inicialização também desliga a versão como administrador.
        if (!on && _s.StartElevated)
        {
            if (!ElevatedStartup.Disable())
            {
                SetToggle(_startupToggle, true);
                Warn(_elevatedCard, "Não foi possível remover: o Windows não confirmou a permissão");
                return;
            }

            _s.StartElevated = false;
            SetToggle(_elevatedToggle, false);
        }

        _s.StartWithWindows = on;

        // Com a tarefa de administrador ativa, a chave Run fica desligada para não abrir duas vezes.
        if (!StartupRegistration.SetEnabled(on && !_s.StartElevated))
        {
            Warn(_startupCard, "Não foi possível alterar a inicialização automática");
        }
    }

    private void OnElevatedChanged(bool on)
    {
        if (_syncing)
        {
            return;
        }

        if (on)
        {
            if (!ElevatedStartup.Enable())
            {
                SetToggle(_elevatedToggle, false);
                Warn(_elevatedCard, "Não ativado: o Windows não confirmou a permissão");
                return;
            }

            _s.StartElevated = true;
            _s.StartWithWindows = true;
            StartupRegistration.SetEnabled(false);
            SetToggle(_startupToggle, true);
        }
        else
        {
            if (!ElevatedStartup.Disable())
            {
                SetToggle(_elevatedToggle, true);
                Warn(_elevatedCard, "Não foi possível desativar: o Windows não confirmou a permissão");
                return;
            }

            _s.StartElevated = false;

            // Volta para a inicialização normal (sem administrador), se ela estiver ligada.
            StartupRegistration.SetEnabled(_s.StartWithWindows);
        }

        _elevatedCard.Description = "Temperatura da CPU desde o início (pede confirmação)";
        _elevatedCard.DescriptionIsWarning = false;
    }

    /// <summary>Muda o interruptor sem disparar a lógica de novo (usado ao desfazer ou sincronizar).</summary>
    private void SetToggle(ToggleSwitch toggle, bool value)
    {
        _syncing = true;
        toggle.Checked = value;
        _syncing = false;
    }

    private static void Warn(SettingsCard card, string message)
    {
        card.Description = message;
        card.DescriptionIsWarning = true;
    }

    private Control CreateWarnThreshold(AppSettings s)
    {
        var number = new NumericUpDown
        {
            Minimum = 40,
            Maximum = 110,
            Value = Math.Clamp(s.Alerts.TempWarnC, 40, 110),
            Width = 72,
            Font = SettingsTheme.Body,
            TextAlign = HorizontalAlignment.Right,
        };

        number.ValueChanged += (_, _) =>
        {
            s.Alerts.TempWarnC = (int)number.Value;
            Session.Commit();
        };

        var unit = new Label
        {
            Text = "°C",
            AutoSize = true,
            Font = SettingsTheme.Body,
            ForeColor = SettingsTheme.Text,
            Margin = new Padding(6, 6, 0, 0),
        };

        return CreateRow(number, unit);
    }
}
