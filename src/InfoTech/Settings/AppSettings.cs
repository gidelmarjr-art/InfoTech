using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace InfoTech.Settings;

/// <summary>
/// Configurações gravadas em <c>%APPDATA%\InfoTech\settings.json</c>
/// (esquema em docs/PROJETO.md, seção 9). Nomes em camelCase no JSON.
/// </summary>
internal sealed class AppSettings
{
    public const int MinUpdateIntervalMs = 1000;

    /// <summary>Posição salva do widget. Nulo = ainda não posicionado (abre no canto do monitor principal).</summary>
    public int? WindowX { get; set; }

    public int? WindowY { get; set; }

    /// <summary>Travar posição: o widget não pode ser arrastado (o botão direito continua abrindo o menu).</summary>
    public bool Locked { get; set; }

    /// <summary>
    /// Ignorar o mouse (click-through): o widget fica visível, mas o clique atravessa para o app de baixo.
    /// Nulo em arquivos de antes de 30/11/2026, quando "travar" também fazia isso: herda o valor de Locked.
    /// </summary>
    public bool? ClickThrough { get; set; }

    [JsonIgnore]
    public bool IsClickThrough => ClickThrough == true;

    public double Opacity { get; set; } = 0.85;

    public string Layout { get; set; } = "horizontal";

    public string Theme { get; set; } = "dark";

    public string AccentColor { get; set; } = "#4CC2FF";

    public double FontScale { get; set; } = 1.0;

    /// <summary>A ordem da lista é a ordem exibida no widget.</summary>
    public List<MetricSetting> Metrics { get; set; } = CreateDefaultMetrics();

    public string TemperatureUnit { get; set; } = "C";

    public AlertSettings Alerts { get; set; } = new();

    public bool Compact { get; set; }

    public bool StartWithWindows { get; set; }

    /// <summary>Iniciar com o Windows já como administrador (tarefa agendada; libera a temperatura da CPU).</summary>
    public bool StartElevated { get; set; }

    /// <summary>Mantém o widget acima de outros apps, inclusive da barra de tarefas.</summary>
    public bool AlwaysOnTop { get; set; } = true;

    /// <summary>Tema da janela de configurações: "system" (padrão, segue o Windows), "light" ou "dark".</summary>
    public string SettingsWindowTheme { get; set; } = "system";

    public int UpdateIntervalMs { get; set; } = MinUpdateIntervalMs;

    public static List<MetricSetting> CreateDefaultMetrics() =>
    [
        new MetricSetting(MetricIds.CpuUsage),
        new MetricSetting(MetricIds.CpuTemp),
        new MetricSetting(MetricIds.GpuUsage),
        new MetricSetting(MetricIds.GpuTemp),
        new MetricSetting(MetricIds.RamUsage) { Unit = MetricSetting.UnitPercent },
    ];

    /// <summary>Cria uma cópia independente, inclusive das listas usadas pela janela de configurações.</summary>
    public AppSettings Clone()
    {
        var copy = new AppSettings();
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>
    /// Copia todos os valores de outra configuração. Mantém a instância atual para que os controles da
    /// janela de configurações continuem apontando para o mesmo objeto.
    /// </summary>
    public void CopyFrom(AppSettings source)
    {
        WindowX = source.WindowX;
        WindowY = source.WindowY;
        Locked = source.Locked;
        ClickThrough = source.ClickThrough;
        Opacity = source.Opacity;
        Layout = source.Layout;
        Theme = source.Theme;
        AccentColor = source.AccentColor;
        FontScale = source.FontScale;
        Metrics = CloneMetrics(source.Metrics);
        TemperatureUnit = source.TemperatureUnit;
        Alerts = new AlertSettings { TempWarnC = source.Alerts.TempWarnC };
        Compact = source.Compact;
        StartWithWindows = source.StartWithWindows;
        StartElevated = source.StartElevated;
        AlwaysOnTop = source.AlwaysOnTop;
        SettingsWindowTheme = source.SettingsWindowTheme;
        UpdateIntervalMs = source.UpdateIntervalMs;
    }

    private static List<MetricSetting> CloneMetrics(List<MetricSetting> metrics)
    {
        var copy = new List<MetricSetting>(metrics.Count);
        foreach (MetricSetting metric in metrics)
        {
            copy.Add(new MetricSetting(metric.Id, metric.Enabled) { Unit = metric.Unit });
        }

        return copy;
    }

    /// <summary>Corrige valores ausentes ou fora do intervalo vindos de um JSON editado à mão.</summary>
    public void Normalize()
    {
        if (UpdateIntervalMs < MinUpdateIntervalMs)
        {
            UpdateIntervalMs = MinUpdateIntervalMs;
        }

        if (Opacity is < 0.2 or > 1.0)
        {
            Opacity = 0.85;
        }

        if (FontScale is < 0.5 or > 3.0)
        {
            FontScale = 1.0;
        }

        // Antes de 30/11/2026, "travar posição" também deixava o clique atravessar: mantém o mesmo comportamento.
        ClickThrough ??= Locked;

        Metrics ??= CreateDefaultMetrics();
        Metrics.RemoveAll(m => m is null || string.IsNullOrEmpty(m.Id));

        // Garante que todas as métricas existam na lista (as que faltarem entram desligadas, no fim).
        foreach (MetricSetting defaults in CreateDefaultMetrics())
        {
            if (!Metrics.Exists(m => m.Id == defaults.Id))
            {
                defaults.Enabled = false;
                Metrics.Add(defaults);
            }
        }

        Alerts ??= new AlertSettings();
        if (Alerts.TempWarnC is < 40 or > 110)
        {
            Alerts.TempWarnC = 80;
        }

        Layout ??= "horizontal";
        Theme ??= "dark";
        AccentColor ??= "#4CC2FF";
        TemperatureUnit ??= "C";
        SettingsWindowTheme ??= "system";
    }
}
