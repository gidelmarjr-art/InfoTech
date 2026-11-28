using System;
using System.Security;
using Microsoft.Win32;

namespace MonitorDesempenho.Sensors;

/// <summary>
/// Diz se a temperatura da CPU pode ser lida. A LibreHardwareMonitor precisa do driver PawnIO
/// (instalado pelo usuário, à parte) e de administrador. Consulta só o registro: não carrega a LHM.
/// </summary>
internal static class CpuTemperatureSupport
{
    public const string PawnIoUrl = "https://pawnio.eu";

    public static bool IsPawnIoInstalled()
    {
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO");
            return key is not null;
        }
        catch (SecurityException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
