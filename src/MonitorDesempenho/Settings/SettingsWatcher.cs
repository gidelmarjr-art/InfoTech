using System;
using System.IO;
using System.Windows.Forms;

namespace MonitorDesempenho.Settings;

/// <summary>
/// Observa o <c>settings.json</c> no modo widget (decisão D-08) e avisa, na thread da UI, quando ele mudou.
/// Junta gravações seguidas com um pequeno atraso antes de avisar. Não cria thread própria.
/// </summary>
internal sealed class SettingsWatcher : IDisposable
{
    private const int DebounceMs = 300;

    private readonly Control _owner;
    private readonly FileSystemWatcher? _watcher;
    private readonly Timer _debounce;
    private readonly Action _restartDebounce;

    public SettingsWatcher(Control owner)
    {
        _owner = owner;
        _restartDebounce = RestartDebounce;
        _debounce = new Timer { Interval = DebounceMs };
        _debounce.Tick += OnDebounceTick;

        try
        {
            Directory.CreateDirectory(SettingsStore.DirectoryPath);
            _watcher = new FileSystemWatcher(SettingsStore.DirectoryPath, Path.GetFileName(SettingsStore.FilePath))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
            };
            _watcher.Changed += OnFileEvent;
            _watcher.Created += OnFileEvent;
            _watcher.Renamed += OnFileEvent;
            _watcher.EnableRaisingEvents = true;
        }
        catch (IOException)
        {
            _watcher = null;
        }
        catch (UnauthorizedAccessException)
        {
            _watcher = null;
        }
    }

    /// <summary>Disparado na thread da UI depois que o arquivo parou de mudar.</summary>
    public event Action? SettingsChanged;

    public void Dispose()
    {
        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
        }

        _debounce.Dispose();
    }

    private void OnFileEvent(object sender, FileSystemEventArgs e)
    {
        if (!_owner.IsHandleCreated || _owner.IsDisposed)
        {
            return;
        }

        try
        {
            _owner.BeginInvoke(_restartDebounce);
        }
        catch (InvalidOperationException)
        {
            // A janela fechou.
        }
    }

    private void RestartDebounce()
    {
        _debounce.Stop();
        _debounce.Start();
    }

    private void OnDebounceTick(object? sender, EventArgs e)
    {
        _debounce.Stop();
        SettingsChanged?.Invoke();
    }
}
