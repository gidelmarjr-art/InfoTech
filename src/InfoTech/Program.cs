using System;
using System.Drawing;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using InfoTech.Native;
using InfoTech.Runtime;
using InfoTech.Sensors;
using InfoTech.Settings;
using InfoTech.SettingsWindow;

namespace InfoTech;

/// <summary>
/// Ponto de entrada. O mesmo .exe roda em dois modos (decisão D-07):
/// sem argumentos sobe o widget; com <c>--settings</c> sobe só a janela de personalização,
/// num processo separado que encerra ao fechar a janela.
/// </summary>
internal static class Program
{
    public const string SettingsArgument = "--settings";

    /// <summary>Usado por "Reiniciar como administrador": espera a instância anterior fechar.</summary>
    public const string ElevatedRestartArgument = "--restart-elevated";

    /// <summary>
    /// Usado pelo instalador (que já roda como administrador): cria a tarefa "Iniciar como administrador"
    /// e encerra, sem abrir o widget. Código de saída 0 = criada.
    /// </summary>
    public const string RegisterElevatedStartupArgument = "--register-elevated-startup";

    private const string WidgetMutexName = @"Local\InfoTech.Widget";
    private const string SettingsMutexName = @"Local\InfoTech.Settings";
    private static readonly TimeSpan RestartWait = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Mensagem que uma segunda cópia do app manda ao widget já aberto para ele reaparecer
    /// (ex.: abrir o app de novo enquanto o widget está oculto).
    /// </summary>
    public static uint ShowWidgetMessage { get; } = NativeMethods.RegisterWindowMessage("InfoTech.ShowWidget");

    /// <summary>Pedido pontual vindo de Configurações para abrir o resumo no processo que possui o buffer.</summary>
    public static uint ShowHistoryMessage { get; } = NativeMethods.RegisterWindowMessage("InfoTech.ShowHistory");

    /// <summary>Verdadeiro se o processo está rodando como administrador.</summary>
    public static bool IsElevated { get; } = CheckElevated();

    [STAThread]
    private static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : string.Empty;

        if (string.Equals(mode, RegisterElevatedStartupArgument, StringComparison.OrdinalIgnoreCase))
        {
            if (!IsElevated || !ElevatedStartup.Enable())
            {
                return 1;
            }

            // Com a tarefa de administrador, a entrada comum (chave Run) sai para não abrir duas vezes.
            StartupRegistration.SetEnabled(false);
            return 0;
        }
        bool settingsMode = string.Equals(mode, SettingsArgument, StringComparison.OrdinalIgnoreCase);
        bool restarting = string.Equals(mode, ElevatedRestartArgument, StringComparison.OrdinalIgnoreCase);

        // RF-09: uma instância por modo.
        using var mutex = new Mutex(true, settingsMode ? SettingsMutexName : WidgetMutexName, out bool createdNew);
        if (!createdNew && !(restarting && WaitForPreviousInstance(mutex)))
        {
            if (settingsMode)
            {
                BringExistingSettingsToFront();
            }
            else
            {
                ShowExistingWidget();
            }

            return 0;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (settingsMode)
        {
            RunSettings(args.Length > 1 ? args[1] : null);
        }
        else
        {
            RunWidget();
        }

        return 0;
    }

    private static void RunWidget()
    {
        StartupRegistration.MigrateLegacy();
        AppSettings settings = SettingsStore.Load();

        using var sensors = new SnapshotPollingService(settings.UpdateIntervalMs, new WindowsSensorProvider());
        using var overlay = new OverlayForm(settings, sensors);
        using var tray = new TrayController(overlay);

        Application.Run(overlay);
    }

    /// <summary>
    /// Abre a janela de configurações no tema escolhido. Se o usuário trocar o tema, a janela fecha e é
    /// recriada no mesmo lugar (as cores dos controles nativos só mudam em janelas novas).
    /// </summary>
    private static void RunSettings(string? section)
    {
        int initialSection = SettingsForm.ParseSection(section);
        Rectangle? bounds = null;

        while (true)
        {
            bool dark = SettingsTheme.ResolveDark(SettingsStore.Load().SettingsWindowTheme);
            SettingsTheme.Apply(dark);
            ApplyNativeColorMode(dark);

            using var window = new SettingsForm(initialSection);
            if (bounds is Rectangle previous)
            {
                window.StartPosition = FormStartPosition.Manual;
                window.Bounds = previous;
            }

            Application.Run(window);

            if (!window.RestartRequested)
            {
                return;
            }

            initialSection = window.CurrentSection;
            bounds = window.Bounds;
        }
    }

    /// <summary>Tema claro/escuro dos controles nativos (listas, botões, barras de rolagem).</summary>
    private static void ApplyNativeColorMode(bool dark)
    {
        // WFO5001: o modo escuro do Windows Forms ainda é marcado como experimental. Usado só na janela de
        // configurações; se algo não ficar perfeito, o pior caso é um controle com cor fora do tema.
#pragma warning disable WFO5001
        Application.SetColorMode(dark ? SystemColorMode.Dark : SystemColorMode.Classic);
#pragma warning restore WFO5001
    }

    /// <summary>O widget já está rodando: pede para ele aparecer (caso esteja oculto) em vez de não fazer nada.</summary>
    private static void ShowExistingWidget()
    {
        nint window = NativeMethods.FindWindow(null, OverlayForm.WindowTitle);
        if (window != 0)
        {
            NativeMethods.PostMessage(window, ShowWidgetMessage, 0, 0);
        }
    }

    /// <summary>
    /// Pede ao widget já aberto para mostrar o histórico que só existe na memória dele. A mensagem é
    /// pontual, não transfere dados e não mantém um canal entre os processos.
    /// </summary>
    internal static bool TryShowExistingHistory()
    {
        nint window = NativeMethods.FindWindow(null, OverlayForm.WindowTitle);
        return window != 0 && PostHistoryMessage(window);
    }

    private static bool PostHistoryMessage(nint window) =>
        ShowHistoryMessage != 0 && NativeMethods.PostMessage(window, ShowHistoryMessage, 0, 0);

    /// <summary>A janela de configurações já está aberta: traz ela para frente em vez de abrir outra.</summary>
    private static void BringExistingSettingsToFront()
    {
        nint window = NativeMethods.FindWindow(null, SettingsForm.WindowTitle);
        if (window != 0)
        {
            NativeMethods.ShowWindow(window, NativeMethods.SW_RESTORE);
            NativeMethods.SetForegroundWindow(window);
        }
    }

    /// <summary>Espera a instância anterior encerrar e liberar o mutex.</summary>
    private static bool WaitForPreviousInstance(Mutex mutex)
    {
        try
        {
            return mutex.WaitOne(RestartWait);
        }
        catch (AbandonedMutexException)
        {
            // A instância anterior saiu sem liberar o mutex: a posse passa para este processo.
            return true;
        }
    }

    private static bool CheckElevated()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
