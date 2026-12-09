using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace InfoTech;

internal sealed class DesktopApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var store = new DesktopSettingsStore();
            var capabilities = DesktopPlatformCapabilities.CreateForCurrentPlatform();
            bool settingsMode = Array.Exists(desktop.Args ?? [], argument => string.Equals(argument, "--settings", StringComparison.OrdinalIgnoreCase));
            desktop.MainWindow = settingsMode
                ? new DesktopSettingsWindow(store, capabilities)
                : new DesktopWidgetWindow(store, capabilities);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
