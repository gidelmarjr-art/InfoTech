using System;
using System.IO;
using System.Text.Json;

namespace InfoTech.Settings;

/// <summary>
/// Lê e grava o <c>settings.json</c>. Se o arquivo não existir ou estiver corrompido, usa os padrões.
/// A gravação é segura (arquivo temporário + substituição), pois o widget pode ler enquanto o painel grava.
/// Fase 4: <c>FileSystemWatcher</c> para recarregar em tempo real.
/// </summary>
internal static class SettingsStore
{
    public static string DirectoryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "InfoTech");

    public static string FilePath { get; } = Path.Combine(DirectoryPath, "settings.json");

    /// <summary>Pasta usada enquanto o app se chamava "Monitor de Desempenho" (antes de 28/11/2026).</summary>
    private static string LegacyFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MonitorDesempenho",
        "settings.json");

    public static AppSettings Load()
    {
        AppSettings? settings = null;

        try
        {
            MigrateLegacyFile();

            if (File.Exists(FilePath))
            {
                using var stream = new FileStream(
                    FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                settings = JsonSerializer.Deserialize(stream, AppSettingsJsonContext.Default.AppSettings);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (JsonException)
        {
        }

        settings ??= new AppSettings();
        settings.Normalize();
        return settings;
    }

    /// <summary>
    /// Na primeira abertura com o nome InfoTech, copia as configurações da pasta antiga para a nova.
    /// O arquivo antigo é mantido (nada do usuário é apagado).
    /// </summary>
    private static void MigrateLegacyFile()
    {
        if (!File.Exists(FilePath) && File.Exists(LegacyFilePath))
        {
            Directory.CreateDirectory(DirectoryPath);
            File.Copy(LegacyFilePath, FilePath, overwrite: false);
        }
    }

    /// <summary>Grava as configurações. Retorna falso se não foi possível (o app continua funcionando).</summary>
    public static bool Save(AppSettings settings)
    {
        string tempPath = FilePath + ".tmp";

        try
        {
            Directory.CreateDirectory(DirectoryPath);

            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, settings, AppSettingsJsonContext.Default.AppSettings);
            }

            File.Move(tempPath, FilePath, overwrite: true);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
