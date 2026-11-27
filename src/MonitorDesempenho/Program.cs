using System;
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

    private const string WidgetMutexName = @"Local\MonitorDesempenho.Widget";
    private const string SettingsMutexName = @"Local\MonitorDesempenho.Settings";

    [STAThread]
    private static int Main(string[] args)
    {
        bool settingsMode = args.Length > 0
            && string.Equals(args[0], SettingsArgument, StringComparison.OrdinalIgnoreCase);

        // RF-09: uma instância por modo. Fase 4: trazer a janela existente para frente.
        using var mutex = new Mutex(true, settingsMode ? SettingsMutexName : WidgetMutexName, out bool createdNew);
        if (!createdNew)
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
}
