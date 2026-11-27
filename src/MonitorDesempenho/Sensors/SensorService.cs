using System;
using System.Threading;
using MonitorDesempenho.Settings;

namespace MonitorDesempenho.Sensors;

/// <summary>
/// Lê os sensores numa thread de fundo (timer do pool de threads) e publica um
/// <see cref="SensorSnapshot"/> a cada intervalo. O evento é disparado FORA da thread da UI.
/// Fases 2 e 3: GPU e temperaturas (a LibreHardwareMonitor só será criada sob demanda).
/// </summary>
internal sealed class SensorService : IDisposable
{
    private readonly CpuUsageReader _cpu = new();
    private readonly MemoryReader _memory = new();
    private readonly Timer _timer;
    private readonly object _sync = new();
    private readonly int _intervalMs;
    private int _inTick;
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

    public void Start()
    {
        lock (_sync)
        {
            if (_disposed || _running)
            {
                return;
            }

            _running = true;

            // Recomeça a medição de CPU do zero para a primeira leitura não ser a média da pausa.
            // A primeira leitura sai depois de um intervalo completo, para ter uma janela de medição real.
            if (Volatile.Read(ref _inTick) == 0)
            {
                _cpu.ResetBaseline();
            }

            _timer.Change(_intervalMs, Timeout.Infinite);
        }
    }

    /// <summary>Pausa as leituras (regra 8: janela oculta não lê sensores).</summary>
    public void Stop()
    {
        lock (_sync)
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
        lock (_sync)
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
    }

    private void OnTick(object? state)
    {
        // Evita duas leituras simultâneas se Start() for chamado durante um tick.
        if (Interlocked.Exchange(ref _inTick, 1) == 1)
        {
            return;
        }

        try
        {
            float? cpu = _cpu.Read();
            _memory.Read(out float? ramPercent, out float? ramUsedGb);
            SnapshotReady?.Invoke(new SensorSnapshot(cpu, ramPercent, ramUsedGb));
        }
        finally
        {
            Volatile.Write(ref _inTick, 0);
        }

        lock (_sync)
        {
            if (_running && !_disposed)
            {
                // Timer de disparo único reagendado a cada leitura: nunca acumula ticks.
                _timer.Change(_intervalMs, Timeout.Infinite);
            }
        }
    }
}
