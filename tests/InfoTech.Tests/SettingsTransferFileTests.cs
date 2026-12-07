using System.Text.Json;
using InfoTech.Settings;
using Xunit;

namespace InfoTech.Tests;

public sealed class SettingsTransferFileTests
{
    [Fact]
    public void RoundTrip_PreservesSettingsAndRecognizesSupportedFormat()
    {
        var original = new AppSettings
        {
            AccentColor = "#ABCDEF",
            ActiveDisplayProfile = "Compacto",
            WindowX = 320,
            WindowY = 180,
        };
        original.Normalize();

        var backup = new SettingsTransferFile { Settings = original };
        string json = JsonSerializer.Serialize(backup, AppSettingsJsonContext.Default.SettingsTransferFile);
        SettingsTransferFile? restored = JsonSerializer.Deserialize(json, AppSettingsJsonContext.Default.SettingsTransferFile);

        Assert.NotNull(restored);
        Assert.True(restored.IsValid);
        Assert.NotNull(restored.Settings);
        Assert.Equal("#ABCDEF", restored.Settings.AccentColor);
        Assert.Equal("Compacto", restored.Settings.ActiveDisplayProfile);
        Assert.Equal(320, restored.Settings.WindowX);
        Assert.Equal(180, restored.Settings.WindowY);
    }

    [Fact]
    public void IsValid_RejectsUnknownFormatOrVersion()
    {
        Assert.False(new SettingsTransferFile { Format = "Outro", Settings = new AppSettings() }.IsValid);
        Assert.False(new SettingsTransferFile { Version = 2, Settings = new AppSettings() }.IsValid);
        Assert.False(new SettingsTransferFile().IsValid);
    }
}
