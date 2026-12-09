using InfoTech;
using Xunit;

namespace InfoTech.Tests;

public sealed class LinuxSensorProviderTests
{
    [Fact]
    public void ParsesCpuTimesIncludingIoWait()
    {
        bool parsed = LinuxSensorProvider.TryParseCpuTimes("cpu  100 20 30 400 50 4 5 6 0 0", out ulong total, out ulong idle);

        Assert.True(parsed);
        Assert.Equal((ulong)615, total);
        Assert.Equal((ulong)450, idle);
    }

    [Fact]
    public void RejectsInvalidCpuStat()
    {
        Assert.False(LinuxSensorProvider.TryParseCpuTimes("cpu  100 invalid", out _, out _));
    }

    [Fact]
    public void ParsesAvailableMemoryWithoutInventingUsage()
    {
        const string memInfo = "MemTotal:       16384000 kB\nMemFree:          100000 kB\nMemAvailable:    4096000 kB\n";

        bool parsed = LinuxSensorProvider.TryParseMemoryInfo(memInfo, out ulong total, out ulong available);

        Assert.True(parsed);
        Assert.Equal((ulong)16384000, total);
        Assert.Equal((ulong)4096000, available);
    }

    [Fact]
    public void RejectsMemoryWhenAvailableExceedsTotal()
    {
        Assert.False(LinuxSensorProvider.TryParseMemoryInfo("MemTotal: 10 kB\nMemAvailable: 11 kB", out _, out _));
    }
}
