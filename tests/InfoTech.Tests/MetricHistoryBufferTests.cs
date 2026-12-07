using InfoTech.History;
using InfoTech.Sensors;
using Xunit;

namespace InfoTech.Tests;

public sealed class MetricHistoryBufferTests
{
    [Fact]
    public void Summary_UsesMinimumMaximumAndAverageOfAvailableValues()
    {
        var buffer = new MetricHistoryBuffer(1_000);
        buffer.Add(new SensorSnapshot(10f, 50f, 20f, null, 40f, 8f));
        buffer.Add(new SensorSnapshot(30f, 70f, 60f, 65f, 80f, 10f));
        buffer.Add(new SensorSnapshot(null, null, null, 75f, 60f, 9f));

        HistorySummary summary = buffer.CreateSummary();

        Assert.Equal(3, summary.SampleCount);
        Assert.True(summary.Cpu.HasData);
        Assert.Equal(10f, summary.Cpu.Minimum);
        Assert.Equal(30f, summary.Cpu.Maximum);
        Assert.Equal(20f, summary.Cpu.Average);
        Assert.Equal(60f, summary.Ram.Average);
        Assert.Equal(60f, summary.CpuTemperature.Average);
        Assert.Equal(65f, summary.GpuTemperature.Minimum);
        Assert.Equal(75f, summary.GpuTemperature.Maximum);
    }

    [Fact]
    public void Buffer_KeepsOnlyCapacityForFiveMinutesAtConfiguredInterval()
    {
        var buffer = new MetricHistoryBuffer(60_000);
        for (int value = 1; value <= 7; value++)
        {
            buffer.Add(new SensorSnapshot(value, null, null, null, null, null));
        }

        HistorySummary summary = buffer.CreateSummary();

        Assert.Equal(5, summary.SampleCount);
        Assert.Equal(3f, summary.Cpu.Minimum);
        Assert.Equal(7f, summary.Cpu.Maximum);
        Assert.Equal(5f, summary.Cpu.Average);
    }

    [Fact]
    public void ChangingIntervalAndClearingDiscardPreviousSamples()
    {
        var buffer = new MetricHistoryBuffer(1_000);
        buffer.Add(new SensorSnapshot(20f, null, null, null, null, null));

        buffer.ConfigureInterval(2_000);
        Assert.Equal(0, buffer.CreateSummary().SampleCount);

        buffer.Add(new SensorSnapshot(40f, null, null, null, null, null));
        buffer.Clear();

        Assert.Equal(0, buffer.CreateSummary().SampleCount);
    }
}
