using MonitorDesempenho.Native;

namespace MonitorDesempenho.Sensors;

/// <summary>
/// Uso total de CPU via <c>GetSystemTimes</c> (decisão D-04): diferença entre duas leituras.
/// Não é thread-safe; o <see cref="SensorService"/> garante uma leitura por vez.
/// </summary>
internal sealed class CpuUsageReader
{
    private ulong _lastIdle;
    private ulong _lastTotal;
    private bool _hasBaseline;

    public CpuUsageReader()
    {
        ResetBaseline();
    }

    /// <summary>Guarda a leitura atual como ponto de partida (útil ao retomar depois de uma pausa).</summary>
    public void ResetBaseline()
    {
        _hasBaseline = NativeMethods.GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
        _lastIdle = idle;
        _lastTotal = kernel + user;
    }

    /// <summary>Porcentagem de uso desde a leitura anterior, ou nulo se não houver dado.</summary>
    public float? Read()
    {
        if (!NativeMethods.GetSystemTimes(out ulong idle, out ulong kernel, out ulong user))
        {
            _hasBaseline = false;
            return null;
        }

        // O tempo de kernel já inclui o tempo ocioso.
        ulong total = kernel + user;

        if (!_hasBaseline)
        {
            _lastIdle = idle;
            _lastTotal = total;
            _hasBaseline = true;
            return null;
        }

        ulong deltaTotal = total - _lastTotal;
        ulong deltaIdle = idle - _lastIdle;
        _lastIdle = idle;
        _lastTotal = total;

        if (deltaTotal == 0 || deltaIdle > deltaTotal)
        {
            return null;
        }

        float busy = (deltaTotal - deltaIdle) * 100f / deltaTotal;
        return busy < 0f ? 0f : busy > 100f ? 100f : busy;
    }
}
