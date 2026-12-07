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
    private readonly SettingsWatcher _watcher;
    private AppSettings _lastSaved;

    public SettingsSession(Control owner)
    {
        Settings = SettingsStore.Load();
        // O estado real vem do Windows (chave Run e tarefa agendada), não do arquivo.
        Settings.StartElevated = ElevatedStartup.IsEnabled();
        Settings.StartWithWindows = Settings.StartElevated || StartupRegistration.IsEnabled();
        _lastSaved = Settings.Clone();
        _saveTimer.Tick += (_, _) => SaveNow();
        _watcher = new SettingsWatcher(owner);
        _watcher.SettingsChanged += ReloadExternalSettings;
    }

    public AppSettings Settings { get; }

    /// <summary>Disparado a cada mudança (a prévia se redesenha).</summary>
    public event Action? Changed;

    /// <summary>Informa que um perfil foi aplicado e que páginas já abertas devem refletir seus valores.</summary>
    public event Action? DisplayProfileChanged;

    /// <summary>Informa que o cartão Personalizado passou a existir e a Início deve ser recriada.</summary>
    public event Action? DisplayProfileListChanged;

    /// <summary>Registra uma mudança: atualiza a prévia agora e agenda a gravação.</summary>
    public void Commit()
    {
        // A posição pertence ao processo do widget; esta janela não deve sobrescrevê-la com a
        // posição que existia quando foi aberta.
        Settings.CaptureActiveDisplayProfile(includePosition: false);
        Changed?.Invoke();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>
    /// Registra uma alteração que pertence à apresentação do widget. Editar um perfil pronto cria
    /// (uma única vez) o perfil Personalizado, sem descaracterizar os presets.
    /// </summary>
    public void CommitDisplayChange()
    {
        bool customActivated = Settings.ActivateCustomDisplayProfile();
        Commit();
        if (customActivated)
        {
            DisplayProfileListChanged?.Invoke();
        }
    }

    public bool SelectDisplayProfile(string name)
    {
        if (!Settings.SelectDisplayProfile(name))
        {
            return false;
        }

        Settings.CaptureActiveDisplayProfile(includePosition: false);
        DisplayProfileChanged?.Invoke();
        Commit();
        return true;
    }

    /// <summary>Restaura o último perfil que tinha métricas após o widget ter sido ocultado automaticamente.</summary>
    public bool RestoreLastVisibleDisplayProfile()
    {
        if (!Settings.RestoreLastVisibleDisplayProfile())
        {
            return false;
        }

        Commit();
        return true;
    }

    /// <summary>
    /// Substitui a sessão pelo backup já validado e grava de uma vez. As opções de inicialização
    /// permanecem sob controle explícito da tela de Comportamento, pois elas alteram o Windows.
    /// </summary>
    public bool Import(AppSettings imported)
    {
        Flush();

        AppSettings previous = Settings.Clone();
        imported.StartWithWindows = Settings.StartWithWindows;
        imported.StartElevated = Settings.StartElevated;
        imported.ImportToken = Guid.NewGuid().ToString("N");
        imported.Normalize();
        Settings.CopyFrom(imported);

        if (!SettingsStore.Save(Settings))
        {
            Settings.CopyFrom(previous);
            return false;
        }

        _lastSaved = Settings.Clone();
        DisplayProfileListChanged?.Invoke();
        DisplayProfileChanged?.Invoke();
        Changed?.Invoke();
        return true;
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
        _watcher.SettingsChanged -= ReloadExternalSettings;
        _watcher.Dispose();
        _saveTimer.Dispose();
    }

    private void SaveNow()
    {
        _saveTimer.Stop();
        Settings.CaptureActiveDisplayProfile(includePosition: false);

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
    /// Espelha uma troca feita pelo widget ou pela bandeja enquanto a janela de Configurações está aberta.
    /// A troca chega pelo mesmo settings.json já usado entre os dois processos; não há canal residente
    /// adicional nem consulta periódica.
    /// </summary>
    private void ReloadExternalSettings()
    {
        // Uma alteração que o usuário acabou de fazer nesta janela deve ser gravada antes de aceitar
        // mudanças externas; assim, a última ação explícita continua vencendo em caso de simultaneidade.
        if (_saveTimer.Enabled)
        {
            SaveNow();
            return;
        }

        if (!SettingsStore.TryLoad(out AppSettings loaded))
        {
            return;
        }

        bool profileChanged = !string.Equals(Settings.ActiveDisplayProfile, loaded.ActiveDisplayProfile, StringComparison.Ordinal);
        bool profilesChanged = !ProfilesEqual(Settings.DisplayProfiles, loaded.DisplayProfiles);

        // Mantém a mesma instância que as páginas abertas já usam; CopyFrom troca também as listas
        // internas de forma segura para que elas vejam o mesmo estado que o widget passou a usar.
        Settings.CopyFrom(loaded);
        _lastSaved = Settings.Clone();

        if (profilesChanged)
        {
            DisplayProfileListChanged?.Invoke();
        }

        if (profileChanged)
        {
            DisplayProfileChanged?.Invoke();
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// Mescla por campo para preservar alterações externas em opções que esta janela não tocou. A posição
    /// é sempre propriedade do widget e, por isso, nunca vem da cópia da janela de configurações.
    /// Em um conflito no mesmo campo, a alteração mais recente feita aqui vence de forma intencional.
    /// </summary>
    private static void MergeLocalChanges(AppSettings baseline, AppSettings edited, AppSettings destination)
    {
        if (edited.Locked != baseline.Locked) destination.Locked = edited.Locked;
        if (edited.SmartPositioningEnabled != baseline.SmartPositioningEnabled)
        {
            destination.SmartPositioningEnabled = edited.SmartPositioningEnabled;
        }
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
        if (edited.Alerts.TemperatureNotificationsEnabled != baseline.Alerts.TemperatureNotificationsEnabled)
        {
            destination.Alerts.TemperatureNotificationsEnabled = edited.Alerts.TemperatureNotificationsEnabled;
        }

        if (edited.StartWithWindows != baseline.StartWithWindows) destination.StartWithWindows = edited.StartWithWindows;
        if (edited.StartElevated != baseline.StartElevated) destination.StartElevated = edited.StartElevated;
        if (edited.AlwaysOnTop != baseline.AlwaysOnTop) destination.AlwaysOnTop = edited.AlwaysOnTop;
        if (!string.Equals(edited.SettingsWindowTheme, baseline.SettingsWindowTheme, StringComparison.Ordinal))
        {
            destination.SettingsWindowTheme = edited.SettingsWindowTheme;
        }

        if (edited.UpdateIntervalMs != baseline.UpdateIntervalMs) destination.UpdateIntervalMs = edited.UpdateIntervalMs;
        if (edited.GlobalShortcutEnabled != baseline.GlobalShortcutEnabled) destination.GlobalShortcutEnabled = edited.GlobalShortcutEnabled;
        if (!string.Equals(edited.GlobalShortcut, baseline.GlobalShortcut, StringComparison.Ordinal)) destination.GlobalShortcut = edited.GlobalShortcut;
        if (edited.FocusModeEnabled != baseline.FocusModeEnabled) destination.FocusModeEnabled = edited.FocusModeEnabled;
        if (edited.EconomyModeEnabled != baseline.EconomyModeEnabled) destination.EconomyModeEnabled = edited.EconomyModeEnabled;
        if (!string.Equals(edited.ActiveDisplayProfile, baseline.ActiveDisplayProfile, StringComparison.Ordinal))
        {
            destination.ActiveDisplayProfile = edited.ActiveDisplayProfile;
        }

        if (!string.Equals(edited.LastVisibleDisplayProfile, baseline.LastVisibleDisplayProfile, StringComparison.Ordinal))
        {
            destination.LastVisibleDisplayProfile = edited.LastVisibleDisplayProfile;
        }

        // A criação do perfil Personalizado precisa acompanhar a alteração; os demais perfis e
        // suas posições continuam sendo preservados da versão mais recente gravada pelo widget.
        if (HasCustomProfile(edited) && !HasCustomProfile(baseline))
        {
            DisplayProfile custom = edited.DisplayProfiles.Find(profile => profile.Name == AppSettings.CustomDisplayProfileName)!;
            destination.DisplayProfiles.RemoveAll(profile => profile.Name == AppSettings.CustomDisplayProfileName);
            destination.DisplayProfiles.Add(custom.Clone());
        }

        // Os campos visuais acima já foram mesclados. Espelha-os no perfil ativo sem tocar na
        // posição, que é atualizada exclusivamente pelo processo residente do widget.
        destination.CaptureActiveDisplayProfile(includePosition: false);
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

    private static bool ProfilesEqual(List<DisplayProfile> left, List<DisplayProfile> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Count; index++)
        {
            if (!string.Equals(left[index].Name, right[index].Name, StringComparison.Ordinal))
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

    private static bool HasCustomProfile(AppSettings settings) =>
        settings.DisplayProfiles.Exists(profile => profile.Name == AppSettings.CustomDisplayProfileName);

}
