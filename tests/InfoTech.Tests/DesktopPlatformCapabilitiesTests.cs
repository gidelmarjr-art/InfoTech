using InfoTech;
using InfoTech.Runtime;
using Xunit;

namespace InfoTech.Tests;

public sealed class DesktopPlatformCapabilitiesTests
{
    [Fact]
    public void XWaylandEnablesOnlyTheCapabilitiesDeliveredByTheHost()
    {
        var capabilities = DesktopPlatformCapabilities.CreateForTesting(isLinux: true, isMacOs: false, hasX11Compatibility: true);

        Assert.True(capabilities.Get(PlatformFeature.AlwaysOnTop).IsAvailable);
        Assert.True(capabilities.Get(PlatformFeature.WidgetDrag).IsAvailable);
        Assert.False(capabilities.Get(PlatformFeature.ClickThrough).IsAvailable);
        Assert.False(capabilities.Get(PlatformFeature.GlobalShortcut).IsAvailable);
    }

    [Fact]
    public void NativeWaylandDoesNotClaimWindowFeaturesItCannotGuarantee()
    {
        var capabilities = DesktopPlatformCapabilities.CreateForTesting(isLinux: true, isMacOs: false, hasX11Compatibility: false);

        Assert.False(capabilities.Get(PlatformFeature.AlwaysOnTop).IsAvailable);
        Assert.False(capabilities.Get(PlatformFeature.WidgetDrag).IsAvailable);
        Assert.Contains("Wayland", capabilities.Get(PlatformFeature.AlwaysOnTop).Description);
    }

    [Fact]
    public void MacosKeepsCpuRamBaseSeparateFromUnsupportedIntegrations()
    {
        var capabilities = DesktopPlatformCapabilities.CreateForTesting(isLinux: false, isMacOs: true, hasX11Compatibility: false);

        Assert.True(capabilities.Get(PlatformFeature.AlwaysOnTop).IsAvailable);
        Assert.True(capabilities.Get(PlatformFeature.WidgetDrag).IsAvailable);
        Assert.False(capabilities.Get(PlatformFeature.FocusMode).IsAvailable);
        Assert.False(capabilities.Get(PlatformFeature.TemperatureNotifications).IsAvailable);
    }
}
