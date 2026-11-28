using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace InfoTech.Settings;

/// <summary>
/// "Iniciar com o Windows" (RF-08) pela chave Run do usuário atual (sem administrador).
/// Iniciar já elevado exige tarefa agendada; isso fica para a Fase 6.
/// </summary>
internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "InfoTech";

    // Nome usado antes de o app se chamar InfoTech (até 28/11/2026).
    private const string LegacyValueName = "MonitorDesempenho";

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

    /// <summary>
    /// Se "iniciar com o Windows" estava ligado com o nome antigo, troca pela entrada nova (apontando
    /// para este executável). Sem isso o Windows continuaria abrindo o .exe antigo.
    /// </summary>
    public static void MigrateLegacy()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key?.GetValue(LegacyValueName) is not string)
            {
                return;
            }

            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return;
        }

        SetEnabled(true);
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
