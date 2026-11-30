using System;
using System.Runtime.CompilerServices;
using System.Threading;
using InfoTech.Settings;

namespace InfoTech.Sensors;

/// <summary>
/// Lê os sensores numa thread de fundo (timer do pool de threads) e publica um
/// <see cref="SensorSnapshot"/> a cada intervalo. O evento é disparado FORA da thread da UI.
/// Leitores caros (GPU e LibreHardwareMonitor) só são criados se a métrica estiver ligada, e são
/// descartados quando ela é desligada (regra de desempenho 3). A criação acontece na thread de fundo,
/// porque abrir a LibreHardwareMonitor pode levar centenas de milissegundos.
/// </summary>
internal sealed class SensorService : IDisposable
{
    private readonly CpuUsageReader _cpu = new();
    private readonly MemoryReader _memory = new();
    private readonly Timer _timer;
    private readonly object _stateLock = new();
    private readonly object _readLock = new();
    private volatile int _intervalMs;

    // Desejado (definido pela UI em Configure) e atual (só mexido dentro de _readLock).
    private volatile bool _wantGpuUsage;
    private volatile bool _wantCpuTemp;
    private volatile bool _wantGpuTemp;
    private GpuUsageReader? _gpu;
    private bool _gpuUnavailable;
    private ITemperatureSource? _temperatures;
    private bool _temperaturesFailed;

    // Média móvel exponencial das temperaturas: o sensor "CPU Package" de notebooks salta vários graus
    // em 1 s a cada pico de uso; a média mostra a tendência real e evita o alerta piscar. Peso 0,35 por
    // leitura ≈ acompanha uma mudança em 2 a 3 segundos. Só dois floats: nada é alocado.
    private const float TemperatureSmoothing = 0.35f;
    private float? _cpuTempSmoothed;
    private float? _gpuTempSmoothed;

    private bool _running;
    private bool _disposed;

    public SensorService(int intervalMs)
    {
        // Regra de desempenho 1: nunca mais rápido que 1 segundo.
        _intervalMs = Math.Max(AppSettings.MinUpdateIntervalMs, intervalMs);
        _timer = new Timer(OnTick, null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>Disparado numa thread de fundo a cada leitura.</summary>
    public event Action<SensorSnapshot>? SnapshotReady;

    /// <summary>
    /// Define quais leituras opcionais estão ligadas. Pode ser chamado a qualquer momento (por exemplo,
    /// quando o settings.json mudar); os leitores são criados ou descartados na próxima leitura.
    /// </summary>
    public void Configure(bool gpuUsage, bool cpuTemperature, bool gpuTemperature)
    {
        _wantGpuUsage = gpuUsage;
        _wantCpuTemp = cpuTemperature;
        _wantGpuTemp = gpuTemperature;
    }

    /// <summary>Muda o intervalo (vale a partir da próxima leitura). Nunca abaixo de 1 segundo.</summary>
    public void SetInterval(int intervalMs)
    {
        _intervalMs = Math.Max(AppSettings.MinUpdateIntervalMs, intervalMs);
    }

    public void Start()
    {
        lock (_stateLock)
        {
            if (_disposed || _running)
            {
                return;
            }

            _running = true;

            // Recomeça a medição de CPU do zero para a primeira leitura não ser a média da pausa.
            // Se uma leitura estiver em andamento, não espera por ela (não trava a UI).
            if (Monitor.TryEnter(_readLock))
            {
                try
                {
                    _cpu.ResetBaseline();
                }
                finally
                {
                    Monitor.Exit(_readLock);
                }
            }

            // A primeira leitura sai depois de um intervalo completo, para ter uma janela de medição real.
            _timer.Change(_intervalMs, Timeout.Infinite);
        }
    }

    /// <summary>Pausa as leituras (regra 8: janela oculta não lê sensores).</summary>
    public void Stop()
    {
        lock (_stateLock)
        {
            _running = false;
            if (!_disposed)
            {
                _timer.Change(Timeout.Infinite, Timeout.Infinite);
            }
        }
    }

    public void Dispose()
    {
        lock (_stateLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _running = false;
        }

        _timer.Dispose();
        SnapshotReady = null;

        // Espera uma leitura em andamento terminar antes de liberar os leitores (regra 11).
        lock (_readLock)
        {
            _gpu?.Dispose();
            _gpu = null;
            _temperatures?.Dispose();
            _temperatures = null;
        }
    }

    private void OnTick(object? state)
    {
        // Uma leitura por vez; se outra estiver em andamento, esta é descartada.
        if (!Monitor.TryEnter(_readLock))
        {
            return;
        }

        SensorSnapshot snapshot;
        try
        {
            if (_disposed)
            {
                return;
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
                    // Falha de driver/sensor não pode derrubar o widget: mostra "—".
                    cpuTemp = null;
                    gpuTemp = null;
                }
            }

            _cpuTempSmoothed = Smooth(_cpuTempSmoothed, cpuTemp);
            _gpuTempSmoothed = Smooth(_gpuTempSmoothed, gpuTemp);

            snapshot = new SensorSnapshot(cpu, _cpuTempSmoothed, gpu, _gpuTempSmoothed, ramPercent, ramUsedGb);
        }
        finally
        {
            Monitor.Exit(_readLock);
        }

        SnapshotReady?.Invoke(snapshot);

        lock (_stateLock)
        {
            if (_running && !_disposed)
            {
                // Timer de disparo único reagendado a cada leitura: nunca acumula ticks.
                _timer.Change(_intervalMs, Timeout.Infinite);
            }
        }
    }

    /// <summary>Aplica a média móvel; sem leitura, zera a média (o widget mostra "—", nunca um valor velho).</summary>
    private static float? Smooth(float? previous, float? current)
    {
        if (current is not float value)
        {
            return null;
        }

        return previous is float last ? last + (TemperatureSmoothing * (value - last)) : value;
    }

    /// <summary>Cria ou descarta os leitores opcionais conforme o que está ligado. Roda dentro de _readLock.</summary>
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
            // Desligou (ou mudou o que lê): libera a LibreHardwareMonitor.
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
                // Biblioteca ou driver indisponível: não tenta de novo a cada segundo.
                _temperaturesFailed = true;
            }
        }
    }

    /// <summary>
    /// Isolado e sem inline: a LibreHardwareMonitor só é carregada quando este método roda pela
    /// primeira vez, e não quando o <see cref="SensorService"/> é compilado (RNF-09).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ITemperatureSource CreateTemperatureSource(bool cpu, bool gpu) =>
        new LhmTemperatureSource(cpu, gpu);
}
