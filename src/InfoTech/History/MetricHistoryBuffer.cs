using System;
using InfoTech.Sensors;

namespace InfoTech.History;

/// <summary>
/// Mantém apenas as leituras recentes do processo do widget. O buffer contém structs e não grava em disco.
/// </summary>
internal sealed class MetricHistoryBuffer
{
    private const int HistoryDurationMs = 5 * 60 * 1000;

    private HistorySample[] _samples = Array.Empty<HistorySample>();
    private int _nextIndex;
    private int _count;
    private int _intervalMs;

    public MetricHistoryBuffer(int intervalMs)
    {
        ConfigureInterval(intervalMs);
    }

    public int Count => _count;

    /// <summary>
    /// Ajusta a capacidade para representar, no máximo, cinco minutos no intervalo atual.
    /// Alterar o intervalo inicia um período recente novo, sem manter referências ou alocações por leitura.
    /// </summary>
    public void ConfigureInterval(int intervalMs)
    {
        int normalizedInterval = Math.Max(1, intervalMs);
        int capacity = Math.Max(1, HistoryDurationMs / normalizedInterval);
        if (_intervalMs == normalizedInterval && _samples.Length == capacity)
        {
            return;
        }

        _samples = new HistorySample[capacity];
        _intervalMs = normalizedInterval;
        _nextIndex = 0;
        _count = 0;
    }

    /// <summary>Inclui uma única leitura já obtida pelo SensorService; não consulta sensores.</summary>
    public void Add(in SensorSnapshot snapshot)
    {
        _samples[_nextIndex] = new HistorySample(snapshot);
        _nextIndex = (_nextIndex + 1) % _samples.Length;
        if (_count < _samples.Length)
        {
            _count++;
        }
    }

    /// <summary>Calcula o resumo apenas quando o usuário pede para vê-lo.</summary>
    public HistorySummary CreateSummary()
    {
        Aggregate cpu = default;
        Aggregate gpu = default;
        Aggregate ram = default;
        Aggregate cpuTemperature = default;
        Aggregate gpuTemperature = default;

        for (int index = 0; index < _count; index++)
        {
            HistorySample sample = _samples[index];
            cpu.Add(sample.CpuPercent);
            gpu.Add(sample.GpuPercent);
            ram.Add(sample.RamPercent);
            cpuTemperature.Add(sample.CpuTemperatureCelsius);
            gpuTemperature.Add(sample.GpuTemperatureCelsius);
        }

        return new HistorySummary(
            _count,
            cpu.ToSummary(),
            gpu.ToSummary(),
            ram.ToSummary(),
            cpuTemperature.ToSummary(),
            gpuTemperature.ToSummary());
    }

    /// <summary>Descarta as leituras ao encerrar o widget.</summary>
    public void Clear()
    {
        Array.Clear(_samples);
        _nextIndex = 0;
        _count = 0;
    }

    private readonly struct HistorySample
    {
        public HistorySample(in SensorSnapshot snapshot)
        {
            CpuPercent = snapshot.CpuPercent;
            GpuPercent = snapshot.GpuPercent;
            RamPercent = snapshot.RamPercent;
            CpuTemperatureCelsius = snapshot.CpuTempC;
            GpuTemperatureCelsius = snapshot.GpuTempC;
        }

        public float? CpuPercent { get; }
        public float? GpuPercent { get; }
        public float? RamPercent { get; }
        public float? CpuTemperatureCelsius { get; }
        public float? GpuTemperatureCelsius { get; }
    }

    private struct Aggregate
    {
        private float _minimum;
        private float _maximum;
        private float _total;
        private int _count;

        public void Add(float? value)
        {
            if (value is not float current)
            {
                return;
            }

            if (_count == 0)
            {
                _minimum = current;
                _maximum = current;
            }
            else
            {
                _minimum = Math.Min(_minimum, current);
                _maximum = Math.Max(_maximum, current);
            }

            _total += current;
            _count++;
        }

        public MetricHistoryValue ToSummary() => _count == 0
            ? default
            : new MetricHistoryValue(_minimum, _maximum, _total / _count, _count);
    }
}

/// <summary>Resumo imutável entregue ao diálogo somente quando ele é aberto.</summary>
internal readonly struct HistorySummary
{
    public HistorySummary(
        int sampleCount,
        MetricHistoryValue cpu,
        MetricHistoryValue gpu,
        MetricHistoryValue ram,
        MetricHistoryValue cpuTemperature,
        MetricHistoryValue gpuTemperature)
    {
        SampleCount = sampleCount;
        Cpu = cpu;
        Gpu = gpu;
        Ram = ram;
        CpuTemperature = cpuTemperature;
        GpuTemperature = gpuTemperature;
    }

    public int SampleCount { get; }
    public MetricHistoryValue Cpu { get; }
    public MetricHistoryValue Gpu { get; }
    public MetricHistoryValue Ram { get; }
    public MetricHistoryValue CpuTemperature { get; }
    public MetricHistoryValue GpuTemperature { get; }
}

/// <summary>Valores mínimo, máximo e média de uma métrica que teve leituras disponíveis.</summary>
internal readonly struct MetricHistoryValue
{
    public MetricHistoryValue(float minimum, float maximum, float average, int sampleCount)
    {
        Minimum = minimum;
        Maximum = maximum;
        Average = average;
        SampleCount = sampleCount;
    }

    public bool HasData => SampleCount > 0;
    public float Minimum { get; }
    public float Maximum { get; }
    public float Average { get; }
    public int SampleCount { get; }
}
