using System;
using System.Windows.Forms;
using InfoTech.Settings;

namespace InfoTech.SettingsWindow;

/// <summary>
/// Configurações em edição na janela de personalização. Cada mudança avisa a prévia na hora e grava
/// o settings.json logo em seguida (juntando mudanças rápidas, como arrastar a opacidade). Não há
/// botão "Salvar" (seção 8 do PROJETO). O widget percebe a gravação e se atualiza (RF-16).
/// </summary>
internal sealed class SettingsSession : IDisposable
{
    private const int SaveDelayMs = 250;

    private readonly Timer _saveTimer = new() { Interval = SaveDelayMs };

    public SettingsSession()
    {
        Settings = SettingsStore.Load();
        // O estado real vem do Windows (chave Run e tarefa agendada), não do arquivo.
        Settings.StartElevated = ElevatedStartup.IsEnabled();
        Settings.StartWithWindows = Settings.StartElevated || StartupRegistration.IsEnabled();
        _saveTimer.Tick += (_, _) => SaveNow();
    }

    public AppSettings Settings { get; }

    /// <summary>Disparado a cada mudança (a prévia se redesenha).</summary>
    public event Action? Changed;

    /// <summary>Registra uma mudança: atualiza a prévia agora e agenda a gravação.</summary>
    public void Commit()
    {
        Changed?.Invoke();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void Flush()
    {
        if (_saveTimer.Enabled)
        {
            SaveNow();
        }
    }

    public void Dispose()
    {
        Flush();
        _saveTimer.Dispose();
    }

    private void SaveNow()
    {
        _saveTimer.Stop();

        // A posição pertence ao widget (ele pode ter sido arrastado com esta janela aberta).
        AppSettings onDisk = SettingsStore.Load();
        Settings.WindowX = onDisk.WindowX;
        Settings.WindowY = onDisk.WindowY;

        SettingsStore.Save(Settings);
    }
}
