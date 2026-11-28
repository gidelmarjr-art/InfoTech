using System;
using System.Drawing;
using System.Windows.Forms;
using MonitorDesempenho.Settings;
using MonitorDesempenho.Ui;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>Comportamento: sempre visível, travar, iniciar com o Windows, intervalo, unidade e alerta (RF-15).</summary>
internal sealed class BehaviorPage : SettingsPage
{
    private static readonly int[] Intervals = [1000, 2000, 3000, 5000];

    public BehaviorPage(SettingsSession session)
        : base("Comportamento", session)
    {
        AppSettings s = session.Settings;

        AddSection("Janela");
        AddCard(FluentIcons.Pin, "Sempre visível", "Acima de outros apps e da barra de tarefas",
            CreateToggle(s.AlwaysOnTop, on => s.AlwaysOnTop = on));

        AddCard(FluentIcons.Lock, "Travar posição", "O mouse atravessa o widget (destrave pela bandeja)",
            CreateToggle(s.Locked, on => s.Locked = on));

        SettingsCard? startupCard = null;
        startupCard = AddCard(FluentIcons.Startup, "Iniciar com o Windows", "Abre o widget ao entrar na sua conta",
            CreateToggle(s.StartWithWindows, on =>
            {
                s.StartWithWindows = on;
                if (!StartupRegistration.SetEnabled(on) && startupCard is not null)
                {
                    startupCard.Description = "Não foi possível alterar a inicialização automática";
                    startupCard.DescriptionIsWarning = true;
                }
            }));

        AddSection("Leituras");
        int intervalIndex = Array.IndexOf(Intervals, s.UpdateIntervalMs);
        AddCard(FluentIcons.Clock, "Intervalo de atualização", "Intervalos maiores gastam ainda menos processador",
            CreateCombo(["1 segundo", "2 segundos", "3 segundos", "5 segundos"], intervalIndex < 0 ? 0 : intervalIndex,
                i => s.UpdateIntervalMs = Intervals[i], width: 160));

        AddCard(FluentIcons.Thermometer, "Unidade de temperatura", null,
            CreateCombo(["Celsius (°C)", "Fahrenheit (°F)"], s.TemperatureUnit == "F" ? 1 : 0,
                i => s.TemperatureUnit = i == 1 ? "F" : "C", width: 160));

        AddCard(FluentIcons.Warning, "Alerta de temperatura", "Temperaturas a partir deste valor ficam em vermelho",
            CreateWarnThreshold(s));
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
