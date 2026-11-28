using System;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using MonitorDesempenho.Sensors;
using MonitorDesempenho.Settings;
using MonitorDesempenho.SettingsWindow;

namespace MonitorDesempenho;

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

    private const string WidgetMutexName = @"Local\MonitorDesempenho.Widget";
    private const string SettingsMutexName = @"Local\MonitorDesempenho.Settings";
    private static readonly TimeSpan RestartWait = TimeSpan.FromSeconds(10);

    /// <summary>Verdadeiro se o processo está rodando como administrador.</summary>
    public static bool IsElevated { get; } = CheckElevated();

    [STAThread]
    private static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : string.Empty;
        bool settingsMode = string.Equals(mode, SettingsArgument, StringComparison.OrdinalIgnoreCase);
        bool restarting = string.Equals(mode, ElevatedRestartArgument, StringComparison.OrdinalIgnoreCase);

        // RF-09: uma instância por modo. Fase 4: trazer a janela existente para frente.
        using var mutex = new Mutex(true, settingsMode ? SettingsMutexName : WidgetMutexName, out bool createdNew);
        if (!createdNew && !(restarting && WaitForPreviousInstance(mutex)))
        {
            return 0;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (settingsMode)
        {
            RunSettings();
        }
        else
        {
            RunWidget();
        }

        return 0;
    }

    private static void RunWidget()
    {
        AppSettings settings = SettingsStore.Load();

        using var sensors = new SensorService(settings.UpdateIntervalMs);
        using var overlay = new OverlayForm(settings, sensors);
        using var tray = new TrayController(overlay);

        Application.Run(overlay);
    }

    private static void RunSettings()
    {
        using var window = new SettingsForm();
        Application.Run(window);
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
