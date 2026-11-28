using System;
using System.Security;
using Microsoft.Win32;

namespace InfoTech.Ui;

/// <summary>Tema claro/escuro escolhido no Windows (Configurações → Personalização → Cores → Modo do aplicativo).</summary>
internal static class WindowsTheme
{
    /// <summary>Texto que acompanha a mensagem WM_SETTINGCHANGE quando o usuário troca o tema do Windows.</summary>
    public const string ChangeNotification = "ImmersiveColorSet";

    public static bool AppsUseDarkTheme()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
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
