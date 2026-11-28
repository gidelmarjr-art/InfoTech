using System;

namespace MonitorDesempenho.Sensors;

/// <summary>
/// Fonte de temperaturas. Existe para o <see cref="SensorService"/> não referenciar tipos da
/// LibreHardwareMonitor diretamente: assim a biblioteca só entra na memória quando
/// <see cref="LhmTemperatureSource"/> é criado (RNF-09).
/// </summary>
internal interface ITemperatureSource : IDisposable
{
    bool ReadsCpu { get; }

    bool ReadsGpu { get; }

    /// <summary>Lê as temperaturas em °C. Nulo = sem leitura (sem sensor, sem administrador etc.).</summary>
    void Read(out float? cpuCelsius, out float? gpuCelsius);
}
