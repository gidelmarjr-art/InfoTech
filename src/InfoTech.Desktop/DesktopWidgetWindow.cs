using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using InfoTech.History;
using InfoTech.Runtime;
using InfoTech.Sensors;
using InfoTech.Settings;

namespace InfoTech;

/// <summary>Widget Unix leve, com menu desenhado na própria janela para funcionar em XWayland e Wayland.</summary>
internal sealed class DesktopWidgetWindow : Window
{
    private readonly DesktopSettingsStore _store;
    private readonly IPlatformCapabilities _capabilities;
    private readonly TextBlock _metrics = new();
    private readonly Border _surface;
    private readonly Border _menu;
    private readonly StackPanel _menuPanel = new() { Spacing = 2, Margin = new Thickness(5) };
    private readonly StackPanel _profilesPanel = new() { Spacing = 1, IsVisible = false, Margin = new Thickness(16, 0, 0, 2) };
    private readonly StackPanel _appearancePanel = new() { Spacing = 1, IsVisible = false, Margin = new Thickness(16, 0, 0, 2) };
    private readonly FileSystemWatcher _watcher;
    private readonly ISensorProvider _sensorProvider;
    private readonly SnapshotPollingService _polling;
    private readonly MetricHistoryBuffer _history;
    private AppSettings _settings;
    private SensorSnapshot _snapshot;
    private DesktopHistoryWindow? _historyWindow;
    private Process? _settingsProcess;

    public DesktopWidgetWindow(DesktopSettingsStore store, IPlatformCapabilities capabilities)
    {
        _store = store;
        _capabilities = capabilities;
        _settings = store.Load();
        _sensorProvider = CreateSensorProvider();
        _polling = new SnapshotPollingService(_settings.UpdateIntervalMs, _sensorProvider);
        _history = new MetricHistoryBuffer(_settings.UpdateIntervalMs);
        _polling.SnapshotReady += OnSnapshotReady;
        Title = "InfoTech";
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;

        _metrics.Margin = new Thickness(14, 8);
        _metrics.VerticalAlignment = VerticalAlignment.Center;
        _metrics.PointerPressed += OnMetricsPointerPressed;
        _surface = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderBrush = new SolidColorBrush(Color.Parse("#454545")),
            BorderThickness = new Thickness(1),
            Child = _metrics,
        };

        _menu = CreateMenu();
        _menu.IsVisible = false;
        Content = new StackPanel
        {
            Spacing = 4,
            Children = { _surface, _menu },
        };
        ConfigurePolling();
        UpdateView();

        Directory.CreateDirectory(store.DirectoryPath);
        _watcher = new FileSystemWatcher(store.DirectoryPath, Path.GetFileName(store.FilePath))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };
        _watcher.Changed += OnSettingsChanged;
        _watcher.Created += OnSettingsChanged;
        _watcher.Renamed += OnSettingsRenamed;
        Opened += (_, _) => StartPollingIfVisible();
        Closed += (_, _) => DisposeRuntimeResources();
        Deactivated += (_, _) => HideMenu();
    }

    private Border CreateMenu()
    {
        AddMenuItem(_menuPanel, "Ocultar widget", HideWidget);
        AddMenuItem(_menuPanel, "Travar posição", ToggleLocked);
        AddMenuItem(_menuPanel, GetMenuText("Ignorar o mouse", PlatformFeature.ClickThrough), ToggleClickThrough);
        AddMenuItem(_menuPanel, GetMenuText("Sempre visível", PlatformFeature.AlwaysOnTop), ToggleAlwaysOnTop);
        AddMenuItem(_menuPanel, "Perfil  ›", ToggleProfiles);
        _menuPanel.Children.Add(_profilesPanel);
        AddMenuItem(_menuPanel, "Aparência rápida  ›", ToggleAppearance);
        _menuPanel.Children.Add(_appearancePanel);
        AddSeparator(_menuPanel);
        AddMenuItem(_menuPanel, "Histórico recente", ShowHistory);
        AddMenuItem(_menuPanel, "Configurações", OpenSettings);
        AddMenuItem(_menuPanel, "Verificar atualizações…", ShowUpdateStatus);
        AddSeparator(_menuPanel);
        AddMenuItem(_menuPanel, "Sair", Close);
        RebuildSubmenus();
        return new Border
        {
            Background = new SolidColorBrush(Color.Parse("#2B2B2B")),
            BorderBrush = new SolidColorBrush(Color.Parse("#4A4A4A")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(4),
            Child = _menuPanel,
        };
    }

    private static ISensorProvider CreateSensorProvider() => OperatingSystem.IsMacOS()
        ? new MacSensorProvider()
        : new LinuxSensorProvider();

    private string GetMenuText(string text, PlatformFeature feature) => _capabilities.Get(feature).IsAvailable
        ? text
        : text + " (indisponível)";

    private static void AddMenuItem(Panel panel, string text, Action action)
    {
        var button = new Button
        {
            Content = text,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10, 7),
            MinWidth = 210,
        };
        button.Click += (_, _) => action();
        panel.Children.Add(button);
    }

    private static void AddSeparator(Panel panel) => panel.Children.Add(new Border
    {
        Height = 1,
        Background = new SolidColorBrush(Color.Parse("#4A4A4A")),
        Margin = new Thickness(6, 4),
    });

    private void RebuildSubmenus()
    {
        _profilesPanel.Children.Clear();
        foreach (DisplayProfile profile in _settings.DisplayProfiles)
        {
            string name = profile.Name;
            AddMenuItem(_profilesPanel, (name == _settings.ActiveDisplayProfile ? "✓  " : "    ") + name, () => ApplyProfile(name));
        }

        _appearancePanel.Children.Clear();
        AddMenuItem(_appearancePanel, "Tema: Conforme o sistema", () => UpdateAppearance(settings => settings.Theme = "system"));
        AddMenuItem(_appearancePanel, "Tema: Escuro", () => UpdateAppearance(settings => settings.Theme = "dark"));
        AddMenuItem(_appearancePanel, "Tema: Claro", () => UpdateAppearance(settings => settings.Theme = "light"));
        AddMenuItem(_appearancePanel, "Opacidade: 100%", () => UpdateAppearance(settings => settings.Opacity = 1));
        AddMenuItem(_appearancePanel, "Opacidade: 85%", () => UpdateAppearance(settings => settings.Opacity = 0.85));
        AddMenuItem(_appearancePanel, "Opacidade: 70%", () => UpdateAppearance(settings => settings.Opacity = 0.70));
        AddMenuItem(_appearancePanel, "Layout: Horizontal", () => UpdateAppearance(settings => settings.Layout = "horizontal"));
        AddMenuItem(_appearancePanel, "Layout: Vertical", () => UpdateAppearance(settings => settings.Layout = "vertical"));
    }

    private void OnMetricsPointerPressed(object? sender, PointerPressedEventArgs eventArgs)
    {
        PointerPointProperties properties = eventArgs.GetCurrentPoint(this).Properties;
        if (properties.IsRightButtonPressed)
        {
            _menu.IsVisible = !_menu.IsVisible;
            eventArgs.Handled = true;
            return;
        }

        if (!_settings.Locked && _capabilities.Get(PlatformFeature.WidgetDrag).IsAvailable && properties.IsLeftButtonPressed)
        {
            HideMenu();
            BeginMoveDrag(eventArgs);
        }
    }

    private void ApplyProfile(string name)
    {
        if (_settings.SelectDisplayProfile(name))
        {
            _settings.CaptureActiveDisplayProfile();
            _store.Save(_settings);
            ConfigurePolling();
            UpdateView();
        }
        HideMenu();
    }

    private void UpdateAppearance(Action<AppSettings> change)
    {
        change(_settings);
        _settings.ActivateCustomDisplayProfile();
        _settings.CaptureActiveDisplayProfile();
        _store.Save(_settings);
        UpdateView();
        HideMenu();
    }

    private void ToggleProfiles()
    {
        _appearancePanel.IsVisible = false;
        _profilesPanel.IsVisible = !_profilesPanel.IsVisible;
        RebuildSubmenus();
    }

    private void ToggleAppearance()
    {
        _profilesPanel.IsVisible = false;
        _appearancePanel.IsVisible = !_appearancePanel.IsVisible;
    }

    private void HideWidget()
    {
        HideMenu();
        _polling.Stop();
        Hide();
    }

    private void ToggleLocked()
    {
        _settings.Locked = !_settings.Locked;
        _store.Save(_settings);
        HideMenu();
    }

    private void ToggleClickThrough()
    {
        if (!EnsureCapability(PlatformFeature.ClickThrough, "Ignorar o mouse"))
        {
            return;
        }

        _settings.ClickThrough = !_settings.IsClickThrough;
        _store.Save(_settings);
        HideMenu();
    }

    private void ToggleAlwaysOnTop()
    {
        if (!EnsureCapability(PlatformFeature.AlwaysOnTop, "Sempre visível"))
        {
            return;
        }

        _settings.AlwaysOnTop = !_settings.AlwaysOnTop;
        _store.Save(_settings);
        Topmost = _settings.AlwaysOnTop;
        HideMenu();
    }

    private void HideMenu() => _menu.IsVisible = false;

    private bool EnsureCapability(PlatformFeature feature, string title)
    {
        PlatformCapability capability = _capabilities.Get(feature);
        if (capability.IsAvailable)
        {
            return true;
        }

        HideMenu();
        var notice = new DesktopNoticeWindow(title, capability.Description);
        notice.Show(this);
        notice.Activate();
        return false;
    }

    private void ShowHistory()
    {
        HideMenu();
        if (_historyWindow is { IsVisible: true })
        {
            _historyWindow.Activate();
            return;
        }

        _historyWindow = new DesktopHistoryWindow(_history.CreateSummary());
        _historyWindow.Closed += (_, _) => _historyWindow = null;
        _historyWindow.Show(this);
        _historyWindow.Activate();
    }

    private void ShowUpdateStatus()
    {
        HideMenu();
        var notice = new DesktopNoticeWindow("Atualizações", "A consulta manual de Releases será conectada ao serviço multiplataforma antes da publicação. Nenhuma consulta de rede é feita automaticamente.");
        notice.Show(this);
        notice.Activate();
    }

    private void OpenSettings()
    {
        HideMenu();
        if (_settingsProcess is { HasExited: false })
        {
            return;
        }

        _settingsProcess?.Dispose();
        _settingsProcess = null;
        string? executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable))
        {
            return;
        }
        try
        {
            var startInfo = new ProcessStartInfo(executable) { UseShellExecute = false };
            startInfo.ArgumentList.Add("--settings");
            _settingsProcess = Process.Start(startInfo);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Sem log persistente: o painel ainda pode ser iniciado com --settings.
        }
    }

    private void OnSettingsChanged(object? sender, FileSystemEventArgs args) => QueueSettingsReload();

    private void OnSettingsRenamed(object? sender, RenamedEventArgs args) => QueueSettingsReload();

    private void QueueSettingsReload() => Dispatcher.UIThread.Post(() =>
    {
        _settings = _store.Load();
        ConfigurePolling();
        UpdateView();
    });

    private void ConfigurePolling()
    {
        _polling.Configure(
            _settings.Metrics.Exists(metric => metric.Id == MetricIds.GpuUsage && metric.Enabled),
            _settings.Metrics.Exists(metric => metric.Id == MetricIds.CpuTemp && metric.Enabled),
            _settings.Metrics.Exists(metric => metric.Id == MetricIds.GpuTemp && metric.Enabled));
        _polling.SetInterval(_settings.UpdateIntervalMs);
        _history.ConfigureInterval(_settings.UpdateIntervalMs);
        if (_settings.HasEnabledMetrics())
        {
            StartPollingIfVisible();
        }
        else
        {
            _polling.Stop();
        }
    }

    private void StartPollingIfVisible()
    {
        if (IsVisible && _settings.HasEnabledMetrics())
        {
            _polling.Start();
        }
    }

    private void OnSnapshotReady(SensorSnapshot snapshot) => Dispatcher.UIThread.Post(() =>
    {
        _snapshot = snapshot;
        _history.Add(snapshot);
        UpdateView();
        _historyWindow?.UpdateSummary(_history.CreateSummary());
    });

    private void DisposeRuntimeResources()
    {
        CloseSettingsProcess();
        _watcher.Dispose();
        _polling.SnapshotReady -= OnSnapshotReady;
        _polling.Dispose();
        _history.Clear();
    }

    private void CloseSettingsProcess()
    {
        Process? settingsProcess = _settingsProcess;
        _settingsProcess = null;
        if (settingsProcess is null)
        {
            return;
        }

        try
        {
            if (!settingsProcess.HasExited)
            {
                settingsProcess.CloseMainWindow();
                if (!settingsProcess.WaitForExit(1200))
                {
                    settingsProcess.Kill(entireProcessTree: true);
                }
            }
        }
        catch (InvalidOperationException)
        {
            // O painel pode ter sido fechado manualmente entre a verificação e a solicitação.
        }
        finally
        {
            settingsProcess.Dispose();
        }
    }

    private void UpdateView()
    {
        RenderMetrics();
        _metrics.FontSize = 15 * _settings.FontScale;
        _surface.Background = new SolidColorBrush(UsesLightWidgetTheme() ? Color.Parse("#F5F5F5") : Color.Parse("#202020"));
        Opacity = _settings.Opacity;
        Topmost = _settings.AlwaysOnTop && _capabilities.Get(PlatformFeature.AlwaysOnTop).IsAvailable;
        RebuildSubmenus();
    }

    private bool UsesLightWidgetTheme()
    {
        if (_settings.Theme == "light")
        {
            return true;
        }

        return _settings.Theme == "system"
            && ActualThemeVariant.Key == Avalonia.Styling.ThemeVariant.Light.Key;
    }

    private void RenderMetrics()
    {
        _metrics.Inlines?.Clear();
        bool first = true;
        string? previousId = null;
        foreach (MetricSetting metric in _settings.Metrics)
        {
            if (!metric.Enabled)
            {
                continue;
            }
            if (!first)
            {
                bool groupedTemperature = IsTemperatureForUsage(metric.Id, previousId);
                if (_settings.Layout == "vertical" && !groupedTemperature)
                {
                    _metrics.Inlines?.Add(new LineBreak());
                }
                else
                {
                    AddText(groupedTemperature ? "  " : "     ", ValueBrush);
                }
            }

            first = false;
            previousId = metric.Id;
            AppendMetric(metric);
        }
        if (first)
        {
            AddText("InfoTech", ValueBrush);
        }
    }

    private void AppendMetric(MetricSetting metric)
    {
        switch (metric.Id)
        {
            case MetricIds.CpuUsage:
                AppendValue("CPU", _snapshot.CpuPercent, "%");
                break;
            case MetricIds.GpuUsage:
                AppendValue("GPU", _snapshot.GpuPercent, "%");
                break;
            case MetricIds.RamUsage:
                if (metric.Unit == MetricSetting.UnitGigabytes)
                {
                    AppendValue("RAM", _snapshot.RamUsedGb, " GB");
                }
                else
                {
                    AppendValue("RAM", _snapshot.RamPercent, "%");
                }
                break;
            case MetricIds.CpuTemp:
                AppendTemperature(_snapshot.CpuTempC);
                break;
            case MetricIds.GpuTemp:
                AppendTemperature(_snapshot.GpuTempC);
                break;
            default:
                AddText("—", ValueBrush);
                break;
        }
    }

    private static bool IsTemperatureForUsage(string current, string? previous) =>
        (current == MetricIds.CpuTemp && previous == MetricIds.CpuUsage)
        || (current == MetricIds.GpuTemp && previous == MetricIds.GpuUsage);

    private void AppendTemperature(float? celsius)
    {
        if (celsius is not float value)
        {
            AddText("—", ValueBrush);
            return;
        }

        float display = _settings.TemperatureUnit == "F" ? value * 9 / 5 + 32 : value;
        IBrush color = value >= _settings.Alerts.TempWarnC
            ? new SolidColorBrush(Color.Parse("#EA526F"))
            : ValueBrush;
        AddText(display.ToString("0", CultureInfo.InvariantCulture) + (_settings.TemperatureUnit == "F" ? "°F" : "°C"), color);
    }

    private void AppendValue(string name, float? value, string suffix)
    {
        // A apresentação padrão do InfoTech usa azul nos rótulos e branco nos valores, como no Windows.
        AddText(name, new SolidColorBrush(Color.Parse("#4CC2FF")));
        AddText(" ", ValueBrush);
        AddText(value is float actual ? actual.ToString("0", CultureInfo.InvariantCulture) + suffix : "—", ValueBrush);
    }

    private IBrush ValueBrush => UsesLightWidgetTheme()
        ? new SolidColorBrush(Color.Parse("#202020"))
        : Brushes.White;

    private void AddText(string text, IBrush brush) => _metrics.Inlines?.Add(new Run { Text = text, Foreground = brush });
}
