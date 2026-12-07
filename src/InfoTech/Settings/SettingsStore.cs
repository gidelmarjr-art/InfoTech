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
        TryLoad(out AppSettings settings);
        return settings;
    }

    /// <summary>
    /// Lê o arquivo. Retorna falso se ele existe mas não pôde ser lido (incompleto, com erro de JSON, em uso);
    /// nesse caso <paramref name="settings"/> recebe os padrões. Arquivo inexistente conta como sucesso.
    /// </summary>
    public static bool TryLoad(out AppSettings settings)
    {
        AppSettings? loaded = null;
        bool ok = true;

        try
        {
            MigrateLegacyFile();

            if (File.Exists(FilePath))
            {
                using var stream = new FileStream(
                    FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                loaded = JsonSerializer.Deserialize(stream, AppSettingsJsonContext.Default.AppSettings);
                ok = loaded is not null;
            }
        }
        catch (IOException)
        {
            ok = false;
        }
        catch (UnauthorizedAccessException)
        {
            ok = false;
        }
        catch (JsonException)
        {
            ok = false;
        }

        settings = loaded ?? new AppSettings();
        settings.Normalize();
        return ok;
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

    /// <summary>Exporta uma cópia versionada das preferências para um JSON escolhido manualmente.</summary>
    public static bool TryExport(string path, AppSettings settings)
    {
        string tempPath = path + ".tmp";

        try
        {
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var file = new SettingsTransferFile { Settings = settings.Clone() };
                JsonSerializer.Serialize(stream, file, AppSettingsJsonContext.Default.SettingsTransferFile);
            }

            File.Move(tempPath, path, overwrite: true);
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

    /// <summary>Lê e valida um backup sem alterar a configuração atual.</summary>
    public static bool TryImport(string path, out AppSettings settings)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            SettingsTransferFile? file = JsonSerializer.Deserialize(stream, AppSettingsJsonContext.Default.SettingsTransferFile);
            if (file is not { IsValid: true })
            {
                settings = new AppSettings();
                return false;
            }

            settings = file.Settings!;
            settings.Normalize();
            return true;
        }
        catch (IOException)
        {
            settings = new AppSettings();
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            settings = new AppSettings();
            return false;
        }
        catch (JsonException)
        {
            settings = new AppSettings();
            return false;
        }
    }
}
