using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace MonitorDesempenho.Settings;

/// <summary>
/// "Iniciar com o Windows" (RF-08) pela chave Run do usuário atual (sem administrador).
/// Iniciar já elevado exige tarefa agendada; isso fica para a Fase 6.
/// </summary>
internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MonitorDesempenho";

    public static bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is string;
        }
        catch (SecurityException)
        {
            return false;
        }
    }

    /// <summary>Liga ou desliga. Retorna falso se não foi possível alterar o registro.</summary>
    public static bool SetEnabled(bool enabled)
    {
        string? exePath = Environment.ProcessPath;
        if (exePath is null)
        {
            return false;
        }

        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
            if (enabled)
            {
                key.SetValue(ValueName, "\"" + exePath + "\"");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }

            return true;
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}
