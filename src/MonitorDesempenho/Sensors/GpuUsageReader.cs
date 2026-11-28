using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using MonitorDesempenho.Native;

namespace MonitorDesempenho.Sensors;

/// <summary>
/// Uso de GPU pelos contadores "GPU Engine" do Windows (PDH), sem a LibreHardwareMonitor (Fase 2).
/// Mesmo critério do Gerenciador de Tarefas: soma a utilização de todos os processos em cada motor
/// (3D, cópia, vídeo...) e mostra o motor mais ocupado. Com duas GPUs, vale a mais ocupada.
/// Não é thread-safe; o <see cref="SensorService"/> garante uma leitura por vez.
/// </summary>
internal sealed unsafe class GpuUsageReader : IDisposable
{
    private const string CounterPath = @"\GPU Engine(*)\Utilization Percentage";
    private const string EngineMarker = "_luid_";

    // Soma por motor. A chave é o hash do nome do motor (sem o "pid_..."), para não criar strings.
    private readonly Dictionary<int, double> _engineTotals = new(128);
    private readonly nint _query;
    private readonly nint _counter;
    private nint _buffer;
    private uint _bufferSize;
    private bool _disposed;

    private GpuUsageReader(nint query, nint counter)
    {
        _query = query;
        _counter = counter;
    }

    ~GpuUsageReader()
    {
        ReleaseNative();
    }

    /// <summary>Cria o leitor, ou retorna nulo se os contadores de GPU não existirem nesta máquina.</summary>
    public static GpuUsageReader? TryCreate()
    {
        if (NativeMethods.PdhOpenQuery(null, 0, out nint query) != NativeMethods.ERROR_SUCCESS)
        {
            return null;
        }

        if (NativeMethods.PdhAddEnglishCounter(query, CounterPath, 0, out nint counter) != NativeMethods.ERROR_SUCCESS)
        {
            NativeMethods.PdhCloseQuery(query);
            return null;
        }

        // Contador de taxa: a primeira coleta só serve de ponto de partida.
        NativeMethods.PdhCollectQueryData(query);
        return new GpuUsageReader(query, counter);
    }

    /// <summary>Porcentagem do motor de GPU mais ocupado desde a leitura anterior, ou nulo.</summary>
    public float? Read()
    {
        if (_disposed || NativeMethods.PdhCollectQueryData(_query) != NativeMethods.ERROR_SUCCESS)
        {
            return null;
        }

        if (!FetchItems(out uint itemCount))
        {
            return null;
        }

        _engineTotals.Clear();
        var items = (NativeMethods.PDH_FMT_COUNTERVALUE_ITEM_DOUBLE*)_buffer;

        for (uint i = 0; i < itemCount; i++)
        {
            ref NativeMethods.PDH_FMT_COUNTERVALUE_ITEM_DOUBLE item = ref items[i];
            if (item.CStatus is not (NativeMethods.PDH_CSTATUS_VALID_DATA or NativeMethods.PDH_CSTATUS_NEW_DATA)
                || item.szName == 0)
            {
                continue;
            }

            // Ex.: "pid_1234_luid_0x00000000_0x0000D1F3_phys_0_eng_3_engtype_3D" → motor = "_luid_..._3D".
            ReadOnlySpan<char> name = MemoryMarshal.CreateReadOnlySpanFromNullTerminated((char*)item.szName);
            int markerIndex = name.IndexOf(EngineMarker.AsSpan(), StringComparison.Ordinal);
            if (markerIndex < 0)
            {
                continue;
            }

            int engineKey = string.GetHashCode(name.Slice(markerIndex), StringComparison.Ordinal);
            ref double total = ref CollectionsMarshal.GetValueRefOrAddDefault(_engineTotals, engineKey, out _);
            total += item.doubleValue;
        }

        if (_engineTotals.Count == 0)
        {
            // Contadores existem, mas nenhum motor ativo nesta leitura: GPU ociosa.
            return itemCount > 0 ? 0f : null;
        }

        double busiest = 0;
        foreach (double total in _engineTotals.Values)
        {
            if (total > busiest)
            {
                busiest = total;
            }
        }

        return busiest > 100 ? 100f : (float)busiest;
    }

    public void Dispose()
    {
        ReleaseNative();
        GC.SuppressFinalize(this);
    }

    /// <summary>Busca os itens no buffer reaproveitado, aumentando-o só quando faltar espaço.</summary>
    private bool FetchItems(out uint itemCount)
    {
        itemCount = 0;

        // Novos processos podem surgir entre as chamadas; tenta algumas vezes.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            uint size = _bufferSize;
            uint status = NativeMethods.PdhGetFormattedCounterArray(
                _counter,
                NativeMethods.PDH_FMT_DOUBLE | NativeMethods.PDH_FMT_NOCAP100,
                ref size,
                out itemCount,
                _buffer);

            if (status == NativeMethods.ERROR_SUCCESS)
            {
                return true;
            }

            if (status != NativeMethods.PDH_MORE_DATA)
            {
                return false;
            }

            // Folga para não realocar a cada processo novo.
            uint newSize = size + 16 * 1024;
            if (_buffer != 0)
            {
                Marshal.FreeHGlobal(_buffer);
            }

            _buffer = Marshal.AllocHGlobal((int)newSize);
            _bufferSize = newSize;
        }

        return false;
    }

    private void ReleaseNative()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        NativeMethods.PdhCloseQuery(_query);

        if (_buffer != 0)
        {
            Marshal.FreeHGlobal(_buffer);
            _buffer = 0;
            _bufferSize = 0;
        }
    }
}
