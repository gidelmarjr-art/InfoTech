using System.Text.Json.Serialization;

namespace MonitorDesempenho.Settings;

/// <summary>Uma métrica do widget: qual é, se aparece e (para RAM) em que unidade.</summary>
internal sealed class MetricSetting
{
    public const string UnitPercent = "percent";
    public const string UnitGigabytes = "gb";

    public MetricSetting()
    {
    }

    public MetricSetting(string id, bool enabled = true)
    {
        Id = id;
        Enabled = enabled;
    }

    public string Id { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Unit { get; set; }
}
