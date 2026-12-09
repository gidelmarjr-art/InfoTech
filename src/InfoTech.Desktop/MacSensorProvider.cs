using System;
using System.Runtime.InteropServices;
using InfoTech.Runtime;
using InfoTech.Sensors;

namespace InfoTech;

/// <summary>
/// Leitor macOS sem processos auxiliares ou privilégios: CPU vem de Mach e RAM de Mach/sysctl.
/// GPU e temperaturas permanecem indisponíveis nesta base, conforme a capacidade da plataforma.
/// </summary>
internal sealed class MacSensorProvider : ISensorProvider
{
    private const string LibSystem = "/usr/lib/libSystem.B.dylib";
    private const int KernelSuccess = 0;
    private const int ProcessorCpuLoadInfo = 2;
    private const int HostVmInfo64 = 4;
    private const int CpuStateCount = 4;
    private const int CpuStateIdle = 2;

    private bool _hasCpuBaseline;
    private ulong _previousCpuTotal;
    private ulong _previousCpuIdle;
    private bool _disposed;

    public void Configure(SensorReadOptions options)
    {
        // GPU e temperaturas não são inicializadas na base macOS: não há fonte nativa leve validada.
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
        return new SensorSnapshot(cpu, null, null, null, ramPercent, ramUsedGb);
    }

    public void Dispose() => _disposed = true;

    /// <summary>Diagnóstico pontual da base macOS, sem criar ciclo de leitura persistente.</summary>
    public static MacSensorAvailability GetAvailability() => new(
        OperatingSystem.IsMacOS() && TryGetPhysicalMemory(out _),
        false,
        false,
        false);

    internal static float? CalculateCpuPercent(ulong previousTotal, ulong previousIdle, ulong currentTotal, ulong currentIdle)
    {
        if (currentTotal < previousTotal || currentIdle < previousIdle)
        {
            return null;
        }

        ulong totalDelta = currentTotal - previousTotal;
        ulong idleDelta = currentIdle - previousIdle;
        if (totalDelta == 0 || idleDelta > totalDelta)
        {
            return null;
        }

        return (float)((totalDelta - idleDelta) * 100d / totalDelta);
    }

    internal static bool TryCalculateMemory(ulong totalBytes, uint pageSize, VmStatistics64 statistics, out float percent, out float usedGb)
    {
        percent = 0;
        usedGb = 0;
        if (totalBytes == 0 || pageSize == 0)
        {
            return false;
        }

        ulong reclaimablePages = (ulong)statistics.FreeCount + statistics.InactiveCount + statistics.SpeculativeCount + statistics.PurgeableCount;
        ulong reclaimableBytes = reclaimablePages * pageSize;
        ulong usedBytes = totalBytes > reclaimableBytes ? totalBytes - reclaimableBytes : 0;
        percent = (float)(usedBytes * 100d / totalBytes);
        usedGb = usedBytes / (1024f * 1024f * 1024f);
        return true;
    }

    private float? ReadCpuUsage()
    {
        IntPtr processorInfo = IntPtr.Zero;
        uint infoCount = 0;
        try
        {
            if (HostProcessorInfo(MachHostSelf(), ProcessorCpuLoadInfo, out uint processorCount, out processorInfo, out infoCount) != KernelSuccess
                || processorInfo == IntPtr.Zero)
            {
                return null;
            }

            ulong expectedCount = (ulong)processorCount * CpuStateCount;
            int count = (int)Math.Min((ulong)infoCount, expectedCount);
            if (count < CpuStateCount)
            {
                return null;
            }

            ulong total = 0;
            ulong idle = 0;
            for (int index = 0; index < count; index++)
            {
                uint ticks = unchecked((uint)Marshal.ReadInt32(processorInfo, index * sizeof(uint)));
                total += ticks;
                if (index % CpuStateCount == CpuStateIdle)
                {
                    idle += ticks;
                }
            }

            if (!_hasCpuBaseline)
            {
                _previousCpuTotal = total;
                _previousCpuIdle = idle;
                _hasCpuBaseline = true;
                return null;
            }

            float? result = CalculateCpuPercent(_previousCpuTotal, _previousCpuIdle, total, idle);
            _previousCpuTotal = total;
            _previousCpuIdle = idle;
            return result;
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
        finally
        {
            if (processorInfo != IntPtr.Zero)
            {
                VmDeallocate(MachTaskSelf(), processorInfo, (nuint)infoCount * sizeof(uint));
            }
        }
    }

    private static void ReadMemory(out float? percent, out float? usedGb)
    {
        percent = null;
        usedGb = null;
        IntPtr memory = IntPtr.Zero;
        try
        {
            if (!TryGetPhysicalMemory(out ulong totalBytes) || HostPageSize(MachHostSelf(), out uint pageSize) != KernelSuccess)
            {
                return;
            }

            int size = Marshal.SizeOf<VmStatistics64>();
            memory = Marshal.AllocHGlobal(size);
            uint count = (uint)(size / sizeof(uint));
            if (HostStatistics64(MachHostSelf(), HostVmInfo64, memory, ref count) != KernelSuccess)
            {
                return;
            }

            VmStatistics64 statistics = Marshal.PtrToStructure<VmStatistics64>(memory);
            if (TryCalculateMemory(totalBytes, pageSize, statistics, out float calculatedPercent, out float calculatedUsedGb))
            {
                percent = calculatedPercent;
                usedGb = calculatedUsedGb;
            }
        }
        catch (DllNotFoundException)
        {
            // Em uma plataforma sem libSystem, o host apresenta ausência em vez de inventar leituras.
        }
        catch (EntryPointNotFoundException)
        {
            // O contrato não depende de versões específicas do macOS.
        }
        finally
        {
            if (memory != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(memory);
            }
        }
    }

    private static bool TryGetPhysicalMemory(out ulong bytes)
    {
        bytes = 0;
        try
        {
            nuint size = (nuint)sizeof(ulong);
            return SysctlByName("hw.memsize", ref bytes, ref size, IntPtr.Zero, 0) == KernelSuccess && bytes > 0;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct VmStatistics64
    {
        public uint FreeCount;
        public uint ActiveCount;
        public uint InactiveCount;
        public uint WireCount;
        public uint ZeroFillCount;
        public uint Reactivations;
        public uint PageIns;
        public uint PageOuts;
        public uint Faults;
        public uint CowFaults;
        public uint Lookups;
        public uint Hits;
        public uint Purges;
        public uint PurgeableCount;
        public uint SpeculativeCount;
        public uint Decompressions;
        public uint Compressions;
        public uint SwapIns;
        public uint SwapOuts;
        public uint CompressorPageCount;
        public uint ThrottledCount;
        public uint ExternalPageCount;
        public uint InternalPageCount;
        public uint TotalUncompressedPages;
    }

    [DllImport(LibSystem, EntryPoint = "mach_host_self")]
    private static extern uint MachHostSelf();

    [DllImport(LibSystem, EntryPoint = "mach_task_self")]
    private static extern uint MachTaskSelf();

    [DllImport(LibSystem, EntryPoint = "host_processor_info")]
    private static extern int HostProcessorInfo(uint host, int flavor, out uint processorCount, out IntPtr processorInfo, out uint processorInfoCount);

    [DllImport(LibSystem, EntryPoint = "vm_deallocate")]
    private static extern int VmDeallocate(uint task, IntPtr address, nuint size);

    [DllImport(LibSystem, EntryPoint = "host_page_size")]
    private static extern int HostPageSize(uint host, out uint pageSize);

    [DllImport(LibSystem, EntryPoint = "host_statistics64")]
    private static extern int HostStatistics64(uint host, int flavor, IntPtr info, ref uint infoCount);

    [DllImport(LibSystem, EntryPoint = "sysctlbyname")]
    private static extern int SysctlByName(string name, ref ulong oldValue, ref nuint oldValueLength, IntPtr newValue, nuint newValueLength);
}

/// <summary>Capacidades da base macOS; GPU e temperatura são deliberadamente adiadas.</summary>
internal readonly record struct MacSensorAvailability(bool CpuAndRam, bool GpuUsage, bool CpuTemperature, bool GpuTemperature);
