using System.Collections.Generic;

namespace InfoTech.Settings;

/// <summary>Conjunto de opções visuais que pode ser aplicado ao widget de uma vez.</summary>
internal sealed class DisplayProfile
{
    public DisplayProfile()
    {
    }

    public DisplayProfile(string name) => Name = name;

    public string Name { get; set; } = string.Empty;

    public List<MetricSetting> Metrics { get; set; } = AppSettings.CreateDefaultMetrics();

    public string Layout { get; set; } = "horizontal";

    public double Opacity { get; set; } = 0.85;

    public int? WindowX { get; set; }

    public int? WindowY { get; set; }

    public string? PositionMonitorDeviceName { get; set; }

    public double? PositionRelativeX { get; set; }

    public double? PositionRelativeY { get; set; }

    public string? PositionAnchor { get; set; }

    public DisplayProfile Clone() => new(Name)
    {
        Metrics = AppSettings.CloneMetrics(Metrics),
        Layout = Layout,
        Opacity = Opacity,
        WindowX = WindowX,
        WindowY = WindowY,
        PositionMonitorDeviceName = PositionMonitorDeviceName,
        PositionRelativeX = PositionRelativeX,
        PositionRelativeY = PositionRelativeY,
        PositionAnchor = PositionAnchor,
    };

    public void Normalize()
    {
        Metrics ??= AppSettings.CreateDefaultMetrics();
        Metrics.RemoveAll(metric => metric is null || string.IsNullOrEmpty(metric.Id));
        foreach (MetricSetting defaults in AppSettings.CreateDefaultMetrics())
        {
            if (!Metrics.Exists(metric => metric.Id == defaults.Id))
            {
                defaults.Enabled = false;
                Metrics.Add(defaults);
            }
        }

        Layout = Layout == "vertical" ? "vertical" : "horizontal";
        if (Opacity is < 0.2 or > 1.0)
        {
            Opacity = 0.85;
        }

        PositionMonitorDeviceName = string.IsNullOrWhiteSpace(PositionMonitorDeviceName) ? null : PositionMonitorDeviceName;
        PositionRelativeX = IsValidRelative(PositionRelativeX) ? PositionRelativeX : null;
        PositionRelativeY = IsValidRelative(PositionRelativeY) ? PositionRelativeY : null;
        if (!WidgetPositioning.IsValidAnchor(PositionAnchor))
        {
            PositionAnchor = null;
        }
    }

    private static bool IsValidRelative(double? value) => value is >= 0 and <= 1;
}
