using InfoTech.Alerts;
using InfoTech.Sensors;
using InfoTech.Settings;
using Xunit;

namespace InfoTech.Tests;

public sealed class TemperatureAlertMonitorTests
{
    [Fact]
    public void Evaluate_WhenDisabled_DoesNotRaiseAnAlert()
    {
        var monitor = new TemperatureAlertMonitor();
        var settings = new AlertSettings { TempWarnC = 80, TemperatureNotificationsEnabled = false };

        TemperatureAlert? alert = monitor.Evaluate(Snapshot(cpuTemp: 95), settings);

        Assert.Null(alert);
    }

    [Fact]
    public void Evaluate_WhenTemperatureCrossesThreshold_RaisesOneAlert()
    {
        var monitor = new TemperatureAlertMonitor();
        var settings = new AlertSettings { TempWarnC = 80, TemperatureNotificationsEnabled = true };

        TemperatureAlert? first = monitor.Evaluate(Snapshot(cpuTemp: 80), settings);
        TemperatureAlert? repeated = monitor.Evaluate(Snapshot(cpuTemp: 85), settings);

        Assert.Equal("CPU", first?.Sensors);
        Assert.Equal(80, first?.TemperatureCelsius);
        Assert.Null(repeated);
    }

    [Fact]
    public void Evaluate_AfterCoolingBelowHysteresis_RaisesAnotherAlertOnNextCrossing()
    {
        var monitor = new TemperatureAlertMonitor();
        var settings = new AlertSettings { TempWarnC = 80, TemperatureNotificationsEnabled = true };

        monitor.Evaluate(Snapshot(cpuTemp: 82), settings);
        monitor.Evaluate(Snapshot(cpuTemp: 78), settings);
        TemperatureAlert? alert = monitor.Evaluate(Snapshot(cpuTemp: 81), settings);

        Assert.NotNull(alert);
        Assert.Equal("CPU", alert?.Sensors);
    }

    [Fact]
    public void Evaluate_WhenBothSensorsCrossTogether_CombinesThemInOneAlert()
    {
        var monitor = new TemperatureAlertMonitor();
        var settings = new AlertSettings { TempWarnC = 80, TemperatureNotificationsEnabled = true };

        TemperatureAlert? alert = monitor.Evaluate(Snapshot(cpuTemp: 81, gpuTemp: 87), settings);

        Assert.Equal("CPU e GPU", alert?.Sensors);
        Assert.Equal(87, alert?.TemperatureCelsius);
    }

    private static SensorSnapshot Snapshot(float? cpuTemp = null, float? gpuTemp = null) =>
        new(cpuPercent: null, cpuTempC: cpuTemp, gpuPercent: null, gpuTempC: gpuTemp, ramPercent: null, ramUsedGb: null);
}
