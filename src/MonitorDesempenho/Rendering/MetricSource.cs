namespace MonitorDesempenho.Rendering;

/// <summary>De onde vem cada valor exibido no widget.</summary>
internal enum MetricSource
{
    CpuUsage,
    CpuTemp,
    GpuUsage,
    GpuTemp,
    RamPercent,
    RamGigabytes,
}
