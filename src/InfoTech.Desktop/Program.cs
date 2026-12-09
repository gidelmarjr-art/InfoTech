using System;
using Avalonia;
using Avalonia.Wayland;

namespace InfoTech;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

/// <summary>
/// Prioriza XWayland em sessões Wayland quando ele estiver disponível: é o backend Linux mais
/// maduro do Avalonia para pop-ups, arraste e pedido de janela acima das demais. Wayland nativo
/// é usado apenas sem XWayland ou quando solicitado explicitamente para diagnóstico.
/// </summary>
    public static AppBuilder BuildAvaloniaApp()
    {
        AppBuilder builder = AppBuilder.Configure<DesktopApp>().UsePlatformDetect();
        bool isLinux = OperatingSystem.IsLinux();
        bool hasX11Compatibility = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY"));
        bool requestNativeWayland = string.Equals(Environment.GetEnvironmentVariable("INFOTECH_LINUX_BACKEND"), "wayland", StringComparison.OrdinalIgnoreCase);
        bool hasWaylandDisplay = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));

        return isLinux && hasWaylandDisplay && (requestNativeWayland || !hasX11Compatibility)
            ? builder.UseWayland()
            : builder;
    }
}
