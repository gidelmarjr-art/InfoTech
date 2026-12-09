using InfoTech;
using Xunit;

namespace InfoTech.Tests;

public sealed class MacSensorProviderTests
{
    [Fact]
    public void CalculatesCpuUsageFromNativeTickDeltas()
    {
        float? usage = MacSensorProvider.CalculateCpuPercent(100, 40, 200, 90);

        Assert.Equal(50f, usage);
    }

    [Fact]
    public void RejectsRegressingNativeTickCounters()
    {
        Assert.Null(MacSensorProvider.CalculateCpuPercent(200, 80, 100, 40));
    }

    [Fact]
    public void CalculatesMemoryUsingReclaimablePages()
    {
        var statistics = new MacSensorProvider.VmStatistics64
        {
            FreeCount = 100,
            InactiveCount = 100,
            SpeculativeCount = 50,
            PurgeableCount = 50,
        };

        bool calculated = MacSensorProvider.TryCalculateMemory(1000UL * 4096, 4096, statistics, out float percent, out float usedGb);

        Assert.True(calculated);
        Assert.Equal(70f, percent);
        Assert.True(usedGb > 0);
    }

    [Fact]
    public void RejectsMemoryWithoutTotalOrPageSize()
    {
        Assert.False(MacSensorProvider.TryCalculateMemory(0, 4096, default, out _, out _));
        Assert.False(MacSensorProvider.TryCalculateMemory(4096, 0, default, out _, out _));
    }
}
