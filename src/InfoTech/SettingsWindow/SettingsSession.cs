using System;
using System.Collections.Generic;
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
    private AppSettings _lastSaved;

    public SettingsSession()
    {
        Settings = SettingsStore.Load();
        // O estado real vem do Windows (chave Run e tarefa agendada), não do arquivo.
        Settings.StartElevated = ElevatedStartup.IsEnabled();
        Settings.StartWithWindows = Settings.StartElevated || StartupRegistration.IsEnabled();
        _lastSaved = Settings.Clone();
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

        // O widget também grava neste arquivo (posição e ações da bandeja). Em vez de sobrescrever
        // tudo com a cópia aberta nesta janela, parte da versão mais recente e aplica somente os
        // campos que o usuário mudou desde o último salvamento desta sessão.
        AppSettings onDisk = SettingsStore.Load();
        MergeLocalChanges(_lastSaved, Settings, onDisk);

        if (SettingsStore.Save(onDisk))
        {
            // Não substitui o objeto nem a lista de métricas desta sessão: os controles já criados
            // mantêm referências a eles. O baseline registra somente o que esta janela conhece; assim,
            // valores externos que ela não tocou continuam sendo preservados no próximo salvamento.
            _lastSaved = Settings.Clone();
        }
    }

    /// <summary>
    /// Mescla por campo para preservar alterações externas em opções que esta janela não tocou. A posição
    /// é sempre propriedade do widget e, por isso, nunca vem da cópia da janela de configurações.
    /// Em um conflito no mesmo campo, a alteração mais recente feita aqui vence de forma intencional.
    /// </summary>
    private static void MergeLocalChanges(AppSettings baseline, AppSettings edited, AppSettings destination)
    {
        if (edited.Locked != baseline.Locked) destination.Locked = edited.Locked;
        if (edited.ClickThrough != baseline.ClickThrough) destination.ClickThrough = edited.ClickThrough;
        if (edited.Opacity != baseline.Opacity) destination.Opacity = edited.Opacity;
        if (!string.Equals(edited.Layout, baseline.Layout, StringComparison.Ordinal)) destination.Layout = edited.Layout;
        if (!string.Equals(edited.Theme, baseline.Theme, StringComparison.Ordinal)) destination.Theme = edited.Theme;
        if (!string.Equals(edited.AccentColor, baseline.AccentColor, StringComparison.Ordinal)) destination.AccentColor = edited.AccentColor;
        if (edited.FontScale != baseline.FontScale) destination.FontScale = edited.FontScale;
        if (!MetricsEqual(edited.Metrics, baseline.Metrics))
        {
            destination.Metrics = CloneMetrics(edited.Metrics);
        }

        if (!string.Equals(edited.TemperatureUnit, baseline.TemperatureUnit, StringComparison.Ordinal))
        {
            destination.TemperatureUnit = edited.TemperatureUnit;
        }

        if (edited.Alerts.TempWarnC != baseline.Alerts.TempWarnC) destination.Alerts.TempWarnC = edited.Alerts.TempWarnC;
        if (edited.Compact != baseline.Compact) destination.Compact = edited.Compact;
        if (edited.StartWithWindows != baseline.StartWithWindows) destination.StartWithWindows = edited.StartWithWindows;
        if (edited.StartElevated != baseline.StartElevated) destination.StartElevated = edited.StartElevated;
        if (edited.AlwaysOnTop != baseline.AlwaysOnTop) destination.AlwaysOnTop = edited.AlwaysOnTop;
        if (!string.Equals(edited.SettingsWindowTheme, baseline.SettingsWindowTheme, StringComparison.Ordinal))
        {
            destination.SettingsWindowTheme = edited.SettingsWindowTheme;
        }

        if (edited.UpdateIntervalMs != baseline.UpdateIntervalMs) destination.UpdateIntervalMs = edited.UpdateIntervalMs;
    }

    private static bool MetricsEqual(List<MetricSetting> left, List<MetricSetting> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Count; index++)
        {
            MetricSetting a = left[index];
            MetricSetting b = right[index];
            if (a.Id != b.Id || a.Enabled != b.Enabled || a.Unit != b.Unit)
            {
                return false;
            }
        }

        return true;
    }

    private static List<MetricSetting> CloneMetrics(List<MetricSetting> metrics)
    {
        var copy = new List<MetricSetting>(metrics.Count);
        foreach (MetricSetting metric in metrics)
        {
            copy.Add(new MetricSetting(metric.Id, metric.Enabled) { Unit = metric.Unit });
        }

        return copy;
    }
}
