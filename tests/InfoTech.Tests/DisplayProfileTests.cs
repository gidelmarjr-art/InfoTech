using System.Linq;
using InfoTech.Settings;
using Xunit;

namespace InfoTech.Tests;

public sealed class DisplayProfileTests
{
    [Fact]
    public void Normalize_CreatesThreeProfilesWithoutChangingExistingDisplay()
    {
        var settings = new AppSettings
        {
            Layout = "vertical",
            Opacity = 0.62,
            WindowX = 120,
            WindowY = 240,
        };

        settings.Normalize();

        Assert.Equal(["Padrão", "Completo", "Compacto"], settings.DisplayProfiles.Select(profile => profile.Name));
        DisplayProfile standard = settings.DisplayProfiles[0];
        Assert.Equal("vertical", standard.Layout);
        Assert.Equal(0.62, standard.Opacity);
        Assert.Equal(120, standard.WindowX);
        Assert.Equal(240, standard.WindowY);
        Assert.Equal(
            [MetricIds.CpuUsage, MetricIds.GpuUsage, MetricIds.RamUsage],
            standard.Metrics.Where(metric => metric.Enabled).Select(metric => metric.Id));
    }

    [Fact]
    public void SelectDisplayProfile_AppliesOnlyTheStoredDisplayValues()
    {
        var settings = new AppSettings();
        settings.Normalize();
        settings.Theme = "light";
        settings.AccentColor = "#FFFFFF";

        Assert.True(settings.SelectDisplayProfile("Compacto"));

        Assert.Equal("Compacto", settings.ActiveDisplayProfile);
        Assert.Equal(1.0, settings.Opacity);
        Assert.Equal(
            [MetricIds.CpuUsage, MetricIds.RamUsage],
            settings.Metrics.Where(metric => metric.Enabled).Select(metric => metric.Id));
        Assert.Equal(
            AppSettings.CreateDefaultMetrics().Select(metric => metric.Id),
            settings.Metrics.Select(metric => metric.Id));
        Assert.Equal("light", settings.Theme);
        Assert.Equal("#FFFFFF", settings.AccentColor);
    }

    [Fact]
    public void CaptureActiveDisplayProfile_PreservesChangesAndPosition()
    {
        var settings = new AppSettings();
        settings.Normalize();
        settings.SelectDisplayProfile("Completo");
        settings.Layout = "vertical";
        settings.Opacity = 0.91;
        settings.WindowX = 560;
        settings.WindowY = 340;
        settings.Metrics.Find(metric => metric.Id == MetricIds.GpuTemp)!.Enabled = true;

        settings.CaptureActiveDisplayProfile();
        settings.SelectDisplayProfile("Padrão");
        settings.SelectDisplayProfile("Completo");

        Assert.Equal("vertical", settings.Layout);
        Assert.Equal(0.91, settings.Opacity);
        Assert.Equal(560, settings.WindowX);
        Assert.Equal(340, settings.WindowY);
        Assert.True(settings.Metrics.Find(metric => metric.Id == MetricIds.GpuTemp)!.Enabled);
    }

    [Fact]
    public void SelectDisplayProfile_GamesEnablesCompleteMetrics()
    {
        var settings = new AppSettings();
        settings.Normalize();

        Assert.True(settings.SelectDisplayProfile("Completo"));

        Assert.Equal(1.0, settings.Opacity);
        Assert.All(settings.Metrics, metric => Assert.True(metric.Enabled));
    }

    [Fact]
    public void Normalize_PreservesEditedLegacyPresetAsCustom()
    {
        var settings = new AppSettings
        {
            ActiveDisplayProfile = "Trabalho",
            Metrics = AppSettings.CreateDefaultMetrics(),
            DisplayProfiles =
            [
                new DisplayProfile("Trabalho") { WindowX = 400, WindowY = 220 },
                new DisplayProfile("Jogos") { Metrics = AppSettings.CreateDefaultMetrics(), Opacity = 0.85 },
                new DisplayProfile("Compacto")
                {
                    Metrics = AppSettings.CreateDefaultMetrics(),
                    Opacity = 0.75,
                    WindowX = 400,
                    WindowY = 220,
                },
            ],
        };

        settings.Normalize();

        Assert.Equal(6, settings.DisplayProfilesVersion);
        Assert.Equal(AppSettings.CustomDisplayProfileName, settings.ActiveDisplayProfile);
        Assert.All(settings.Metrics, metric => Assert.True(metric.Enabled));
        Assert.Equal(0.85, settings.Opacity);
        Assert.Equal(400, settings.WindowX);
        Assert.Equal(220, settings.WindowY);
    }

    [Fact]
    public void Normalize_PreservesLegacyCompactCustomization()
    {
        var settings = new AppSettings
        {
            ActiveDisplayProfile = "Compacto",
            DisplayProfilesVersion = 4,
            DisplayProfiles =
            [
                new DisplayProfile("Padrão"),
                new DisplayProfile("Completo") { Metrics = AppSettings.CreateDefaultMetrics(), Opacity = 1.0 },
                new DisplayProfile("Compacto")
                {
                    Metrics =
                    [
                        new MetricSetting(MetricIds.CpuUsage),
                        new MetricSetting(MetricIds.RamUsage) { Unit = MetricSetting.UnitPercent },
                    ],
                    Opacity = 0.70,
                },
            ],
        };

        settings.Normalize();

        Assert.Equal(6, settings.DisplayProfilesVersion);
        Assert.Equal(AppSettings.CustomDisplayProfileName, settings.ActiveDisplayProfile);
        Assert.Equal(0.70, settings.Opacity);
        Assert.Equal(
            [MetricIds.CpuUsage, MetricIds.RamUsage],
            settings.Metrics.Where(metric => metric.Enabled).Select(metric => metric.Id));
    }

    [Fact]
    public void ActivateCustomDisplayProfile_PreservesTheBuiltInPreset()
    {
        var settings = new AppSettings();
        settings.Normalize();
        settings.SelectDisplayProfile("Completo");
        settings.Metrics.Find(metric => metric.Id == MetricIds.GpuTemp)!.Enabled = false;

        Assert.True(settings.ActivateCustomDisplayProfile());
        settings.CaptureActiveDisplayProfile();

        Assert.Equal(AppSettings.CustomDisplayProfileName, settings.ActiveDisplayProfile);
        Assert.Contains(settings.DisplayProfiles, profile => profile.Name == AppSettings.CustomDisplayProfileName);

        settings.SelectDisplayProfile("Completo");
        Assert.True(settings.Metrics.Find(metric => metric.Id == MetricIds.GpuTemp)!.Enabled);

        settings.SelectDisplayProfile(AppSettings.CustomDisplayProfileName);
        Assert.False(settings.Metrics.Find(metric => metric.Id == MetricIds.GpuTemp)!.Enabled);
    }

    [Fact]
    public void RestoreLastVisibleDisplayProfile_RestoresAProfileAfterAllMetricsAreDisabled()
    {
        var settings = new AppSettings();
        settings.Normalize();
        settings.SelectDisplayProfile("Completo");
        settings.Metrics.Find(metric => metric.Id == MetricIds.GpuTemp)!.Enabled = false;
        settings.ActivateCustomDisplayProfile();
        settings.CaptureActiveDisplayProfile();

        settings.Metrics.ForEach(metric => metric.Enabled = false);
        settings.CaptureActiveDisplayProfile();

        Assert.False(settings.HasEnabledMetrics());
        Assert.Equal(AppSettings.CustomDisplayProfileName, settings.LastVisibleDisplayProfile);
        Assert.True(settings.RestoreLastVisibleDisplayProfile());
        Assert.True(settings.HasEnabledMetrics());
        Assert.False(settings.Metrics.Find(metric => metric.Id == MetricIds.GpuTemp)!.Enabled);
    }
}
