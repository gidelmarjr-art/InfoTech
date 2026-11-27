using System.Runtime.InteropServices;
using MonitorDesempenho.Native;

namespace MonitorDesempenho.Sensors;

/// <summary>
/// Uso de RAM física via <c>GlobalMemoryStatusEx</c> (decisão D-04).
/// </summary>
internal sealed class MemoryReader
{
    private const float BytesPerGb = 1024f * 1024f * 1024f;

    /// <summary>Lê a porcentagem e os GB usados. Retorna falso (e nulos) se a leitura falhar.</summary>
    public bool Read(out float? percent, out float? usedGb)
    {
        var status = new NativeMethods.MEMORYSTATUSEX
        {
            dwLength = (uint)Marshal.SizeOf<NativeMethods.MEMORYSTATUSEX>(),
        };

        if (!NativeMethods.GlobalMemoryStatusEx(ref status) || status.ullTotalPhys == 0)
        {
            percent = null;
            usedGb = null;
            return false;
        }

        ulong used = status.ullTotalPhys - status.ullAvailPhys;
        percent = used * 100f / status.ullTotalPhys;
        usedGb = used / BytesPerGb;
        return true;
    }
}
