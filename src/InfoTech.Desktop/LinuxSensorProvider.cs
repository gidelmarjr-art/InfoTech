using System;
using System.Globalization;
using System.IO;
using InfoTech.Runtime;
using InfoTech.Sensors;

namespace InfoTech;

/// <summary>
/// Leitor Linux sem processos auxiliares: CPU e RAM vêm de procfs; GPU e temperaturas são solicitadas
/// somente quando a métrica correspondente estiver ativa e o driver expuser um arquivo sysfs conhecido.
/// </summary>
internal sealed class LinuxSensorProvider : ISensorProvider
{
    private const string ProcStat = "/proc/stat";
    private const string ProcMemInfo = "/proc/meminfo";
    private const string DrmPath = "/sys/class/drm";
    private const string ThermalPath = "/sys/class/thermal";
    private const string HwmonPath = "/sys/class/hwmon";

    private bool _wantGpuUsage;
    private bool _wantCpuTemperature;
    private bool _wantGpuTemperature;
    private bool _hasCpuBaseline;
    private ulong _previousCpuTotal;
    private ulong _previousCpuIdle;
    private string? _gpuBusyPath;
    private string? _cpuTemperaturePath;
    private string? _gpuTemperaturePath;
    private bool _gpuUsageResolved;
    private bool _cpuTemperatureResolved;
    private bool _gpuTemperatureResolved;
    private bool _disposed;

    public void Configure(SensorReadOptions options)
    {
        _wantGpuUsage = options.GpuUsage;
        _wantCpuTemperature = options.CpuTemperature;
        _wantGpuTemperature = options.GpuTemperature;
    }

    public void ResetBaseline() => _hasCpuBaseline = false;

    public SensorSnapshot Read()
    {
        if (_disposed)
        {
            return default;
        }

        float? cpu = ReadCpuUsage();
        ReadMemory(out float? ramPercent, out float? ramUsedGb);
        float? gpu = _wantGpuUsage ? ReadGpuUsage() : null;
        float? cpuTemperature = _wantCpuTemperature ? ReadCpuTemperature() : null;
        float? gpuTemperature = _wantGpuTemperature ? ReadGpuTemperature() : null;
        return new SensorSnapshot(cpu, cpuTemperature, gpu, gpuTemperature, ramPercent, ramUsedGb);
    }

    public void Dispose() => _disposed = true;

    /// <summary>Diagnóstico pontual, sem iniciar timer ou abrir nenhum sensor.</summary>
    public static LinuxSensorAvailability GetAvailability() => new(
        File.Exists(ProcStat) && File.Exists(ProcMemInfo),
        FindGpuBusyPath() is not null,
        FindCpuTemperaturePath() is not null,
        FindGpuTemperaturePath() is not null);

    private float? ReadCpuUsage()
    {
        try
        {
            string stat = File.ReadAllText(ProcStat);
            int lineEnd = stat.IndexOf('\n');
            string line = lineEnd >= 0 ? stat[..lineEnd] : stat;
            if (!TryParseCpuTimes(line, out ulong total, out ulong idle)) return null;

            if (!_hasCpuBaseline)
            {
                _previousCpuTotal = total;
                _previousCpuIdle = idle;
                _hasCpuBaseline = true;
                return null;
            }

            ulong totalDelta = total - _previousCpuTotal;
            ulong idleDelta = idle - _previousCpuIdle;
            _previousCpuTotal = total;
            _previousCpuIdle = idle;
            if (totalDelta == 0 || idleDelta > totalDelta)
            {
                return null;
            }

            return (float)((totalDelta - idleDelta) * 100d / totalDelta);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void ReadMemory(out float? percent, out float? usedGb)
    {
        percent = null;
        usedGb = null;
        try
        {
            if (!TryParseMemoryInfo(File.ReadAllText(ProcMemInfo), out ulong totalKb, out ulong availableKb))
            {
                return;
            }

            ulong usedKb = totalKb - availableKb;
            percent = (float)(usedKb * 100d / totalKb);
            usedGb = usedKb / (1024f * 1024f);
        }
        catch (IOException)
        {
            // O widget mantém a última apresentação válida e usa — nesta leitura.
        }
        catch (UnauthorizedAccessException)
        {
            // Alguns sandboxes restringem procfs; ausência é preferível a um valor inventado.
        }
    }

    private float? ReadGpuUsage()
    {
        if (!_gpuUsageResolved)
        {
            _gpuBusyPath = FindGpuBusyPath();
            _gpuUsageResolved = true;
        }

        return TryReadFloat(_gpuBusyPath, 1f);
    }

    private float? ReadCpuTemperature()
    {
        if (!_cpuTemperatureResolved)
        {
            _cpuTemperaturePath = FindCpuTemperaturePath();
            _cpuTemperatureResolved = true;
        }

        return TryReadFloat(_cpuTemperaturePath, 1000f);
    }

    private float? ReadGpuTemperature()
    {
        if (!_gpuTemperatureResolved)
        {
            _gpuTemperaturePath = FindGpuTemperaturePath();
            _gpuTemperatureResolved = true;
        }

        return TryReadFloat(_gpuTemperaturePath, 1000f);
    }

    private static float? TryReadFloat(string? path, float divisor)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            return float.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                ? value / divisor
                : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static ulong ParseMemInfoValue(string line)
    {
        ReadOnlySpan<char> value = line.AsSpan(line.IndexOf(':') + 1).TrimStart();
        int end = value.IndexOf(' ');
        return ulong.TryParse(end >= 0 ? value[..end] : value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong parsed) ? parsed : 0;
    }

    internal static bool TryParseCpuTimes(string line, out ulong total, out ulong idle)
    {
        total = 0;
        idle = 0;
        string[] fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 5 || fields[0] != "cpu") return false;
        for (int index = 1; index < fields.Length; index++)
        {
            if (!ulong.TryParse(fields[index], NumberStyles.None, CultureInfo.InvariantCulture, out ulong value)) return false;
            total += value;
        }

        if (!ulong.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out idle)) return false;
        if (fields.Length > 5 && ulong.TryParse(fields[5], NumberStyles.None, CultureInfo.InvariantCulture, out ulong ioWait)) idle += ioWait;
        return total > 0;
    }

    internal static bool TryParseMemoryInfo(string contents, out ulong totalKb, out ulong availableKb)
    {
        totalKb = 0;
        availableKb = 0;
        foreach (string line in contents.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("MemTotal:", StringComparison.Ordinal)) totalKb = ParseMemInfoValue(line);
            else if (line.StartsWith("MemAvailable:", StringComparison.Ordinal)) availableKb = ParseMemInfoValue(line);
            if (totalKb != 0 && availableKb != 0) break;
        }
        return totalKb != 0 && availableKb <= totalKb;
    }

    private static string? FindGpuBusyPath()
    {
        foreach (string card in EnumerateDirectories(DrmPath, "card*"))
        {
            string path = Path.Combine(card, "device", "gpu_busy_percent");
            if (File.Exists(path)) return path;
        }
        return null;
    }

    private static string? FindGpuTemperaturePath()
    {
        foreach (string card in EnumerateDirectories(DrmPath, "card*"))
        {
            string? temperature = FindFirstTemperature(Path.Combine(card, "device", "hwmon"));
            if (temperature is not null) return temperature;
        }
        return null;
    }

    private static string? FindCpuTemperaturePath()
    {
        foreach (string zone in EnumerateDirectories(ThermalPath, "thermal_zone*"))
        {
            string typePath = Path.Combine(zone, "type");
            if (!TryReadText(typePath, out string type) || !LooksLikeCpuTemperature(type)) continue;
            string input = Path.Combine(zone, "temp");
            if (File.Exists(input)) return input;
        }

        foreach (string hwmon in EnumerateDirectories(HwmonPath, "hwmon*"))
        {
            if (!TryReadText(Path.Combine(hwmon, "name"), out string name) || !LooksLikeCpuTemperature(name)) continue;
            string? temperature = FindFirstTemperature(hwmon);
            if (temperature is not null) return temperature;
        }
        return null;
    }

    private static string? FindFirstTemperature(string directory)
    {
        foreach (string hwmon in EnumerateDirectories(directory, "hwmon*"))
        {
            string input = Path.Combine(hwmon, "temp1_input");
            if (File.Exists(input)) return input;
        }

        string direct = Path.Combine(directory, "temp1_input");
        return File.Exists(direct) ? direct : null;
    }

    private static bool LooksLikeCpuTemperature(string name)
    {
        string value = name.Trim().ToLowerInvariant();
        return value.Contains("cpu", StringComparison.Ordinal)
            || value.Contains("core", StringComparison.Ordinal)
            || value.Contains("pkg", StringComparison.Ordinal)
            || value.Contains("k10temp", StringComparison.Ordinal)
            || value.Contains("zenpower", StringComparison.Ordinal);
    }

    private static bool TryReadText(string path, out string text)
    {
        try
        {
            text = File.ReadAllText(path);
            return true;
        }
        catch (IOException) { text = string.Empty; return false; }
        catch (UnauthorizedAccessException) { text = string.Empty; return false; }
    }

    private static string[] EnumerateDirectories(string root, string pattern)
    {
        try { return Directory.Exists(root) ? Directory.GetDirectories(root, pattern) : []; }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }
}

/// <summary>Disponibilidade descoberta uma vez para diagnóstico, sem manter recursos abertos.</summary>
internal readonly record struct LinuxSensorAvailability(bool CpuAndRam, bool GpuUsage, bool CpuTemperature, bool GpuTemperature);
