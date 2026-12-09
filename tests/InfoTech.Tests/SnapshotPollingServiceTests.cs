using System;
using InfoTech.Runtime;
using InfoTech.Sensors;
using Xunit;

namespace InfoTech.Tests;

public sealed class SnapshotPollingServiceTests
{
    [Fact]
    public void Configure_ForwardsOnlyTheRequestedOptionalSensors()
    {
        var provider = new StubSensorProvider();
        using var service = new SnapshotPollingService(1_000, provider);

        service.Configure(gpuUsage: true, cpuTemperature: false, gpuTemperature: true);

        Assert.Equal(new SensorReadOptions(true, false, true), provider.Options);
    }

    [Fact]
    public void Dispose_ReleasesThePlatformProvider()
    {
        var provider = new StubSensorProvider();
        var service = new SnapshotPollingService(1_000, provider);

        service.Dispose();

        Assert.True(provider.Disposed);
    }

    [Fact]
    public void VisibilityState_KeepsAutomaticReasonsIndependent()
    {
        var state = new WidgetVisibilityState();

        state.HideForNoMetrics();
        state.HideForFocusMode();
        state.RestoreMetrics();

        Assert.False(state.IsHiddenForNoMetrics);
        Assert.True(state.IsHiddenForFocusMode);

        state.ResetAutomaticReasons();

        Assert.False(state.IsHiddenForFocusMode);
    }

    private sealed class StubSensorProvider : ISensorProvider
    {
        public SensorReadOptions Options { get; private set; }
        public bool Disposed { get; private set; }

        public void Configure(SensorReadOptions options) => Options = options;

        public void ResetBaseline()
        {
        }

        public SensorSnapshot Read() => default;

        public void Dispose() => Disposed = true;
    }
}
