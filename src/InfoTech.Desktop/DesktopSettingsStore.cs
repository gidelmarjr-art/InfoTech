using System;
using System.IO;
using System.Text.Json;
using InfoTech.Settings;

namespace InfoTech;

/// <summary>Armazena preferências do host Unix em XDG ou Application Support, sem reutilizar estado Windows.</summary>
internal sealed class DesktopSettingsStore
{
    public string DirectoryPath { get; }
    public string FilePath { get; }

    public DesktopSettingsStore()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        DirectoryPath = OperatingSystem.IsMacOS()
            ? Path.Combine(home, "Library", "Application Support", "InfoTech")
            : Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } xdg ? xdg : Path.Combine(home, ".config"), "InfoTech");
        FilePath = Path.Combine(DirectoryPath, "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                AppSettings? settings = JsonSerializer.Deserialize(stream, AppSettingsJsonContext.Default.AppSettings);
                if (settings is not null)
                {
                    settings.Normalize();
                    return settings;
                }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }

        var fallback = new AppSettings();
        fallback.Normalize();
        return fallback;
    }

    public bool Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            string temporary = FilePath + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, settings, AppSettingsJsonContext.Default.AppSettings);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, FilePath, overwrite: true);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (ArgumentException) { return false; }
    }

    public bool TryExport(string path, AppSettings settings)
    {
        try
        {
            string fullPath = ResolveExternalPath(path);
            string? directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
            JsonSerializer.Serialize(stream, new SettingsTransferFile { Settings = settings.CreatePortableCopy() }, AppSettingsJsonContext.Default.SettingsTransferFile);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (ArgumentException) { return false; }
    }

    public bool TryImport(string path, AppSettings current, out AppSettings imported)
    {
        imported = current;
        try
        {
            using var stream = new FileStream(ResolveExternalPath(path), FileMode.Open, FileAccess.Read, FileShare.Read);
            SettingsTransferFile? file = JsonSerializer.Deserialize(stream, AppSettingsJsonContext.Default.SettingsTransferFile);
            if (file is null || !file.IsValid)
            {
                return false;
            }

            current.ApplyPortablePreferences(file.Settings!);
            imported = current;
            return Save(imported);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (JsonException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private static string ResolveExternalPath(string path)
    {
        string trimmed = path.Trim();
        if (trimmed == "~" || trimmed.StartsWith("~/", StringComparison.Ordinal) || trimmed.StartsWith("~\\", StringComparison.Ordinal))
        {
            string relative = trimmed.Length == 1 ? string.Empty : trimmed[2..];
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), relative);
        }

        return Path.GetFullPath(trimmed);
    }
}
