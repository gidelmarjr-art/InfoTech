using System;
using System.Threading;
using InfoTech.Runtime;
using InfoTech.Sensors;
using InfoTech.Settings;

namespace InfoTech.Runtime;

/// <summary>
/// Agenda leituras sem conhecer a plataforma. Usa um único timer de disparo único e nunca executa
/// duas leituras ao mesmo tempo; hosts fornecem somente o adaptador de sensores apropriado.
/// </summary>
internal sealed class SnapshotPollingService : IDisposable
{
    private readonly ISensorProvider _provider;
    private readonly Timer _timer;
    private readonly object _stateLock = new();
    private readonly object _readLock = new();
    private volatile int _intervalMs;
    private bool _running;
    private bool _disposed;

    public SnapshotPollingService(int intervalMs, ISensorProvider provider)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _intervalMs = Math.Max(AppSettings.MinUpdateIntervalMs, intervalMs);
        _timer = new Timer(OnTick, null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>Disparado fora da thread da UI após uma leitura já concluída.</summary>
    public event Action<SensorSnapshot>? SnapshotReady;

    public void Configure(bool gpuUsage, bool cpuTemperature, bool gpuTemperature) =>
        _provider.Configure(new SensorReadOptions(gpuUsage, cpuTemperature, gpuTemperature));

    /// <summary>Muda o intervalo sem permitir frequência maior que uma leitura por segundo.</summary>
    public void SetInterval(int intervalMs) =>
        _intervalMs = Math.Max(AppSettings.MinUpdateIntervalMs, intervalMs);

    public void Start()
    {
        lock (_stateLock)
        {
            if (_disposed || _running)
            {
                return;
            }

            _running = true;
            if (Monitor.TryEnter(_readLock))
            {
                try
                {
                    _provider.ResetBaseline();
                }
                finally
                {
                    Monitor.Exit(_readLock);
                }
            }

            _timer.Change(_intervalMs, Timeout.Infinite);
        }
    }

    /// <summary>Pausa o ciclo quando o widget está oculto.</summary>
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
        lock (_readLock)
        {
            _provider.Dispose();
        }
    }

    private void OnTick(object? state)
    {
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

            snapshot = _provider.Read();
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
                _timer.Change(_intervalMs, Timeout.Infinite);
            }
        }
    }
}
