using System;
using System.Drawing;
using System.Security;
using Microsoft.Win32;
using MonitorDesempenho.Ui;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>
/// Cores e fontes da janela de configurações, no estilo das Configurações do Windows 11, em tema claro
/// ou escuro. O tema é escolhido ao abrir a janela (<see cref="Apply"/>); trocar o tema recria a janela.
/// Fontes criadas uma vez e compartilhadas; o processo inteiro encerra ao fechar a janela.
/// </summary>
internal static class SettingsTheme
{
    public const string ModeSystem = "system";
    public const string ModeLight = "light";
    public const string ModeDark = "dark";

    public static readonly Font Body = new("Segoe UI", 10f);
    public static readonly Font Caption = new("Segoe UI", 9f);
    public static readonly Font Section = new("Segoe UI Semibold", 10.5f);
    public static readonly Font PageTitle = new("Segoe UI Semibold", 21f);
    public static readonly Font AppTitle = new("Segoe UI", 9f);
    public static readonly Font Icon = FluentIcons.CreateFont(13f);
    public static readonly Font SmallIcon = FluentIcons.CreateFont(10f);

    static SettingsTheme()
    {
        Apply(dark: false);
    }

    public static bool IsDark { get; private set; }

    public static Color Window { get; private set; }

    public static Color Card { get; private set; }

    public static Color CardHover { get; private set; }

    public static Color CardBorder { get; private set; }

    public static Color Text { get; private set; }

    public static Color SubText { get; private set; }

    public static Color DisabledText { get; private set; }

    public static Color Accent { get; private set; }

    public static Color NavHover { get; private set; }

    public static Color NavSelected { get; private set; }

    public static Color ToggleOff { get; private set; }

    public static Color ToggleKnobOn { get; private set; }

    public static Color ToggleKnobOff { get; private set; }

    public static Color SwatchOutline { get; private set; }

    public static Color Warning { get; private set; }

    /// <summary>Define a paleta. Chamado antes de criar a janela.</summary>
    public static void Apply(bool dark)
    {
        IsDark = dark;

        if (dark)
        {
            // Paleta das Configurações do Windows 11 no modo escuro.
            Window = Color.FromArgb(32, 32, 32);
            Card = Color.FromArgb(43, 43, 43);
            CardHover = Color.FromArgb(50, 50, 50);
            CardBorder = Color.FromArgb(29, 29, 29);
            Text = Color.FromArgb(255, 255, 255);
            SubText = Color.FromArgb(200, 200, 200);
            DisabledText = Color.FromArgb(100, 100, 100);
            Accent = Color.FromArgb(76, 194, 255);
            NavHover = Color.FromArgb(45, 45, 45);
            NavSelected = Color.FromArgb(45, 45, 45);
            ToggleOff = Color.FromArgb(205, 205, 205);
            ToggleKnobOn = Color.FromArgb(0, 0, 0);
            ToggleKnobOff = Color.FromArgb(205, 205, 205);
            SwatchOutline = Color.FromArgb(70, 255, 255, 255);
            Warning = Color.FromArgb(252, 206, 74);
        }
        else
        {
            Window = Color.FromArgb(243, 243, 243);
            Card = Color.FromArgb(251, 251, 251);
            CardHover = Color.FromArgb(246, 246, 246);
            CardBorder = Color.FromArgb(229, 229, 229);
            Text = Color.FromArgb(26, 26, 26);
            SubText = Color.FromArgb(96, 96, 96);
            DisabledText = Color.FromArgb(190, 190, 190);
            Accent = Color.FromArgb(0, 95, 184);
            NavHover = Color.FromArgb(234, 234, 234);
            NavSelected = Color.FromArgb(234, 234, 234);
            ToggleOff = Color.FromArgb(135, 135, 135);
            ToggleKnobOn = Color.FromArgb(255, 255, 255);
            ToggleKnobOff = Color.FromArgb(90, 90, 90);
            SwatchOutline = Color.FromArgb(40, 0, 0, 0);
            Warning = Color.FromArgb(157, 93, 0);
        }
    }

    /// <summary>Converte a opção salva ("system", "light", "dark") em claro/escuro.</summary>
    public static bool ResolveDark(string? mode) => mode switch
    {
        ModeDark => true,
        ModeLight => false,
        _ => SystemUsesDarkTheme(),
    };

    /// <summary>Lê a preferência "Modo do aplicativo" do Windows (Personalização → Cores).</summary>
    public static bool SystemUsesDarkTheme()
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
