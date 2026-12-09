using InfoTech.Settings;
using Xunit;

namespace InfoTech.Tests;

public sealed class PortableSettingsTests
{
    [Fact]
    public void CreatePortableCopy_RemovesPlatformIntegrationAndPosition()
    {
        var settings = new AppSettings { WindowX = 120, WindowY = 80, StartWithWindows = true, GlobalShortcutEnabled = true, FocusModeEnabled = true, Locked = true };
        settings.Normalize();

        AppSettings portable = settings.CreatePortableCopy();

        Assert.Null(portable.WindowX);
        Assert.False(portable.StartWithWindows);
        Assert.False(portable.GlobalShortcutEnabled);
        Assert.False(portable.FocusModeEnabled);
        Assert.False(portable.Locked);
    }

    [Fact]
    public void ApplyPortablePreferences_PreservesLocalStartupAndPosition()
    {
        var local = new AppSettings { WindowX = 10, StartWithWindows = true };
        local.Normalize();
        var imported = new AppSettings { AccentColor = "#ABCDEF", WindowX = 900, StartWithWindows = false };
        imported.Normalize();

        local.ApplyPortablePreferences(imported);

        Assert.Equal("#ABCDEF", local.AccentColor);
        Assert.Equal(10, local.WindowX);
        Assert.True(local.StartWithWindows);
    }
}
