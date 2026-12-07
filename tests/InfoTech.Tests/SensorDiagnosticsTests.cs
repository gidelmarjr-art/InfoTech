using InfoTech.Sensors;
using InfoTech.Settings;
using Xunit;

namespace InfoTech.Tests;

public sealed class SensorDiagnosticsTests
{
    [Fact]
    public void CpuTemperature_Disabled_ExplainsHowToEnableIt()
    {
        SensorDiagnostic result = SensorDiagnostics.Describe(MetricIds.CpuTemp, enabled: false, pawnIoInstalled: false);

        Assert.True(result.IsWarning);
        Assert.Contains("desativada em Métricas", result.Description);
    }

    [Fact]
    public void CpuTemperature_EnabledWithoutPawnIo_ExplainsInstallationAndElevation()
    {
        SensorDiagnostic result = SensorDiagnostics.Describe(MetricIds.CpuTemp, enabled: true, pawnIoInstalled: false);

        Assert.True(result.IsWarning);
        Assert.Contains("PawnIO", result.Description);
        Assert.Contains("administrador", result.Description);
    }

    [Fact]
    public void CpuTemperature_EnabledWithPawnIo_ExplainsElevation()
    {
        SensorDiagnostic result = SensorDiagnostics.Describe(MetricIds.CpuTemp, enabled: true, pawnIoInstalled: true);

        Assert.True(result.IsWarning);
        Assert.Contains("instalado", result.Description);
        Assert.Contains("administrador", result.Description);
    }

    [Fact]
    public void GpuUsage_Enabled_ExplainsDriverRequirement()
    {
        SensorDiagnostic result = SensorDiagnostics.Describe(MetricIds.GpuUsage, enabled: true, pawnIoInstalled: false);

        Assert.True(result.IsWarning);
        Assert.Contains("GPU Engine", result.Description);
    }
}
