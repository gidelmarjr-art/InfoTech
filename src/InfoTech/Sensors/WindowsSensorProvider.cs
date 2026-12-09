using System;
using System.Runtime.CompilerServices;
using InfoTech.Runtime;

namespace InfoTech.Sensors;

/// <summary>
/// Adaptador Windows para o ciclo portátil de snapshots. Mantém os leitores nativos e a LHM
/// isolados do runtime para que outros sistemas possam fornecer suas próprias fontes.
/// </summary>
internal sealed class WindowsSensorProvider : ISensorProvider
{
    private readonly CpuUsageReader _cpu = new();
    private readonly MemoryReader _memory = new();
    private volatile bool _wantGpuUsage;
    private volatile bool _wantCpuTemp;
    private volatile bool _wantGpuTemp;
    private GpuUsageReader? _gpu;
    private bool _gpuUnavailable;
    private ITemperatureSource? _temperatures;
    private bool _temperaturesFailed;
    private const float TemperatureSmoothing = 0.35f;
    private float? _cpuTempSmoothed;
    private float? _gpuTempSmoothed;
    private bool _disposed;

    public void Configure(SensorReadOptions options)
    {
        _wantGpuUsage = options.GpuUsage;
        _wantCpuTemp = options.CpuTemperature;
        _wantGpuTemp = options.GpuTemperature;
    }

    public void ResetBaseline() => _cpu.ResetBaseline();

    /// <summary>Executado somente pela thread de leitura do runtime.</summary>
    public SensorSnapshot Read()
    {
        if (_disposed)
        {
            return default;
        }

        ReconcileReaders();
        float? cpu = _cpu.Read();
        _memory.Read(out float? ramPercent, out float? ramUsedGb);
        float? gpu = _gpu?.Read();

        float? cpuTemp = null;
        float? gpuTemp = null;
        if (_temperatures is not null)
        {
            try
            {
                _temperatures.Read(out cpuTemp, out gpuTemp);
            }
            catch (Exception)
            {
                cpuTemp = null;
                gpuTemp = null;
            }
        }

        _cpuTempSmoothed = Smooth(_cpuTempSmoothed, cpuTemp);
        _gpuTempSmoothed = Smooth(_gpuTempSmoothed, gpuTemp);
        return new SensorSnapshot(cpu, _cpuTempSmoothed, gpu, _gpuTempSmoothed, ramPercent, ramUsedGb);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _gpu?.Dispose();
        _gpu = null;
        _temperatures?.Dispose();
        _temperatures = null;
    }

    private static float? Smooth(float? previous, float? current)
    {
        if (current is not float value)
        {
            return null;
        }

        return previous is float last ? last + (TemperatureSmoothing * (value - last)) : value;
    }

    private void ReconcileReaders()
    {
        bool wantGpuUsage = _wantGpuUsage;
        if (wantGpuUsage && _gpu is null && !_gpuUnavailable)
        {
            _gpu = GpuUsageReader.TryCreate();
            _gpuUnavailable = _gpu is null;
        }
        else if (!wantGpuUsage && _gpu is not null)
        {
            _gpu.Dispose();
            _gpu = null;
        }

        bool wantCpuTemp = _wantCpuTemp;
        bool wantGpuTemp = _wantGpuTemp;
        if (_temperatures is not null
            && (_temperatures.ReadsCpu != wantCpuTemp || _temperatures.ReadsGpu != wantGpuTemp))
        {
            _temperatures.Dispose();
            _temperatures = null;
            _temperaturesFailed = false;
        }

        if (_temperatures is null && !_temperaturesFailed && (wantCpuTemp || wantGpuTemp))
        {
            try
            {
                _temperatures = CreateTemperatureSource(wantCpuTemp, wantGpuTemp);
            }
            catch (Exception)
            {
                _temperaturesFailed = true;
            }
        }
    }

    /// <summary>Mantém a LHM fora do carregamento inicial.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ITemperatureSource CreateTemperatureSource(bool cpu, bool gpu) =>
        new LhmTemperatureSource(cpu, gpu);
}
