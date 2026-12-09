using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace InfoTech.Settings;

/// <summary>
/// Configurações gravadas em <c>%APPDATA%\InfoTech\settings.json</c>
/// (esquema em docs/PROJETO.md, seção 9). Nomes em camelCase no JSON.
/// </summary>
internal sealed class AppSettings
{
    public const int MinUpdateIntervalMs = 1000;
    private const int CurrentDisplayProfilesVersion = 6;
    public const string CustomDisplayProfileName = "Personalizado";

    /// <summary>Posição salva do widget. Nulo = ainda não posicionado (abre no canto do monitor principal).</summary>
    public int? WindowX { get; set; }

    public int? WindowY { get; set; }

    /// <summary>Ativa encaixe nos cantos e restauração proporcional ao monitor.</summary>
    public bool SmartPositioningEnabled { get; set; }

    /// <summary>Monitor em que a posição proporcional foi registrada.</summary>
    public string? PositionMonitorDeviceName { get; set; }

    /// <summary>Posição proporcional no monitor salvo, de 0 a 1.</summary>
    public double? PositionRelativeX { get; set; }

    public double? PositionRelativeY { get; set; }

    /// <summary>Canto escolhido por encaixe; nulo quando a posição é livre.</summary>
    public string? PositionAnchor { get; set; }

    /// <summary>Travar posição: o widget não pode ser arrastado (o botão direito continua abrindo o menu).</summary>
    public bool Locked { get; set; }

    /// <summary>
    /// Ignorar o mouse (click-through): o widget fica visível, mas o clique atravessa para o app de baixo.
    /// Nulo em arquivos de antes de 30/11/2026, quando "travar" também fazia isso: herda o valor de Locked.
    /// </summary>
    public bool? ClickThrough { get; set; }

    [JsonIgnore]
    public bool IsClickThrough => ClickThrough == true;

    public double Opacity { get; set; } = 0.85;

    public string Layout { get; set; } = "horizontal";

    public string Theme { get; set; } = "dark";

    public string AccentColor { get; set; } = "#4CC2FF";

    public double FontScale { get; set; } = 1.0;

    /// <summary>A ordem da lista é a ordem exibida no widget.</summary>
    public List<MetricSetting> Metrics { get; set; } = CreateDefaultMetrics();

    public string TemperatureUnit { get; set; } = "C";

    public AlertSettings Alerts { get; set; } = new();

    public bool StartWithWindows { get; set; }

    /// <summary>Iniciar com o Windows já como administrador (tarefa agendada; libera a temperatura da CPU).</summary>
    public bool StartElevated { get; set; }

    /// <summary>Mantém o widget acima de outros apps, inclusive da barra de tarefas.</summary>
    public bool AlwaysOnTop { get; set; } = true;

    /// <summary>Tema da janela de configurações: "system" (padrão, segue o Windows), "light" ou "dark".</summary>
    public string SettingsWindowTheme { get; set; } = "system";

    public int UpdateIntervalMs { get; set; } = MinUpdateIntervalMs;
    public bool GlobalShortcutEnabled { get; set; }
    public string GlobalShortcut { get; set; } = GlobalShortcutCombination.DefaultText;
    public bool FocusModeEnabled { get; set; }
    public bool EconomyModeEnabled { get; set; }

    /// <summary>
    /// Identificador gravado somente após uma importação. Permite ao widget distinguir uma restauração
    /// intencional de backup de uma atualização comum e reaplicar a posição do perfil importado.
    /// </summary>
    public string? ImportToken { get; set; }

    /// <summary>Nome do perfil visual aplicado no widget.</summary>
    public string ActiveDisplayProfile { get; set; } = "Padrão";

    /// <summary>Último perfil com ao menos uma métrica, usado para restaurar um widget ocultado automaticamente.</summary>
    public string LastVisibleDisplayProfile { get; set; } = "Padrão";

    /// <summary>Perfis de exibição prontos para alternar pelo painel ou pela bandeja.</summary>
    public List<DisplayProfile> DisplayProfiles { get; set; } = [];

    /// <summary>Permite migrar os perfis padrão sem alterar as posições escolhidas pelo usuário.</summary>
    public int DisplayProfilesVersion { get; set; }

    public static List<MetricSetting> CreateDefaultMetrics() =>
    [
        new MetricSetting(MetricIds.CpuUsage),
        new MetricSetting(MetricIds.CpuTemp),
        new MetricSetting(MetricIds.GpuUsage),
        new MetricSetting(MetricIds.GpuTemp),
        new MetricSetting(MetricIds.RamUsage) { Unit = MetricSetting.UnitPercent },
    ];

    /// <summary>Cria uma cópia independente, inclusive das listas usadas pela janela de configurações.</summary>
    public AppSettings Clone()
    {
        var copy = new AppSettings();
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>Cria um backup que contém só escolhas portáveis, nunca permissões ou integração local.</summary>
    public AppSettings CreatePortableCopy()
    {
        AppSettings copy = Clone();
        copy.ClearPlatformState();
        return copy;
    }

    /// <summary>Aplica somente preferências portáveis e preserva o estado específico da plataforma atual.</summary>
    public void ApplyPortablePreferences(AppSettings source)
    {
        AppSettings portable = source.CreatePortableCopy();
        Opacity = portable.Opacity;
        Layout = portable.Layout;
        Theme = portable.Theme;
        AccentColor = portable.AccentColor;
        FontScale = portable.FontScale;
        Metrics = CloneMetrics(portable.Metrics);
        TemperatureUnit = portable.TemperatureUnit;
        Alerts = portable.Alerts;
        SettingsWindowTheme = portable.SettingsWindowTheme;
        UpdateIntervalMs = portable.UpdateIntervalMs;
        EconomyModeEnabled = portable.EconomyModeEnabled;
        ActiveDisplayProfile = portable.ActiveDisplayProfile;
        LastVisibleDisplayProfile = portable.LastVisibleDisplayProfile;
        DisplayProfiles = CloneProfiles(portable.DisplayProfiles);
        DisplayProfilesVersion = portable.DisplayProfilesVersion;
        Normalize();
    }

    /// <summary>
    /// Copia todos os valores de outra configuração. Mantém a instância atual para que os controles da
    /// janela de configurações continuem apontando para o mesmo objeto.
    /// </summary>
    public void CopyFrom(AppSettings source)
    {
        WindowX = source.WindowX;
        WindowY = source.WindowY;
        SmartPositioningEnabled = source.SmartPositioningEnabled;
        PositionMonitorDeviceName = source.PositionMonitorDeviceName;
        PositionRelativeX = source.PositionRelativeX;
        PositionRelativeY = source.PositionRelativeY;
        PositionAnchor = source.PositionAnchor;
        Locked = source.Locked;
        ClickThrough = source.ClickThrough;
        Opacity = source.Opacity;
        Layout = source.Layout;
        Theme = source.Theme;
        AccentColor = source.AccentColor;
        FontScale = source.FontScale;
        Metrics = CloneMetrics(source.Metrics);
        TemperatureUnit = source.TemperatureUnit;
        Alerts = new AlertSettings
        {
            TempWarnC = source.Alerts.TempWarnC,
            TemperatureNotificationsEnabled = source.Alerts.TemperatureNotificationsEnabled,
        };
        StartWithWindows = source.StartWithWindows;
        StartElevated = source.StartElevated;
        AlwaysOnTop = source.AlwaysOnTop;
        SettingsWindowTheme = source.SettingsWindowTheme;
        UpdateIntervalMs = source.UpdateIntervalMs;
        GlobalShortcutEnabled = source.GlobalShortcutEnabled;
        GlobalShortcut = source.GlobalShortcut;
        FocusModeEnabled = source.FocusModeEnabled;
        EconomyModeEnabled = source.EconomyModeEnabled;
        ImportToken = source.ImportToken;
        ActiveDisplayProfile = source.ActiveDisplayProfile;
        LastVisibleDisplayProfile = source.LastVisibleDisplayProfile;
        DisplayProfiles = CloneProfiles(source.DisplayProfiles);
        DisplayProfilesVersion = source.DisplayProfilesVersion;
    }

    private void ClearPlatformState()
    {
        WindowX = null;
        WindowY = null;
        SmartPositioningEnabled = false;
        PositionMonitorDeviceName = null;
        PositionRelativeX = null;
        PositionRelativeY = null;
        PositionAnchor = null;
        Locked = false;
        ClickThrough = false;
        StartWithWindows = false;
        StartElevated = false;
        AlwaysOnTop = true;
        GlobalShortcutEnabled = false;
        FocusModeEnabled = false;
        ImportToken = null;
        foreach (DisplayProfile profile in DisplayProfiles)
        {
            profile.WindowX = null;
            profile.WindowY = null;
            profile.PositionMonitorDeviceName = null;
            profile.PositionRelativeX = null;
            profile.PositionRelativeY = null;
            profile.PositionAnchor = null;
        }
    }

    internal static List<MetricSetting> CloneMetrics(List<MetricSetting> metrics)
    {
        var copy = new List<MetricSetting>(metrics.Count);
        foreach (MetricSetting metric in metrics)
        {
            copy.Add(new MetricSetting(metric.Id, metric.Enabled) { Unit = metric.Unit });
        }

        return copy;
    }

    /// <summary>Corrige valores ausentes ou fora do intervalo vindos de um JSON editado à mão.</summary>
    public void Normalize()
    {
        if (UpdateIntervalMs < MinUpdateIntervalMs)
        {
            UpdateIntervalMs = MinUpdateIntervalMs;
        }

        if (Opacity is < 0.2 or > 1.0)
        {
            Opacity = 0.85;
        }

        if (FontScale is < 0.5 or > 3.0)
        {
            FontScale = 1.0;
        }

        PositionMonitorDeviceName = string.IsNullOrWhiteSpace(PositionMonitorDeviceName) ? null : PositionMonitorDeviceName;
        PositionRelativeX = IsValidRelative(PositionRelativeX) ? PositionRelativeX : null;
        PositionRelativeY = IsValidRelative(PositionRelativeY) ? PositionRelativeY : null;
        if (!WidgetPositioning.IsValidAnchor(PositionAnchor))
        {
            PositionAnchor = null;
        }

        // Antes de 30/11/2026, "travar posição" também deixava o clique atravessar: mantém o mesmo comportamento.
        ClickThrough ??= Locked;

        Metrics ??= CreateDefaultMetrics();
        Metrics.RemoveAll(m => m is null || string.IsNullOrEmpty(m.Id));

        // Garante que todas as métricas existam na lista (as que faltarem entram desligadas, no fim).
        foreach (MetricSetting defaults in CreateDefaultMetrics())
        {
            if (!Metrics.Exists(m => m.Id == defaults.Id))
            {
                defaults.Enabled = false;
                Metrics.Add(defaults);
            }
        }

        Alerts ??= new AlertSettings();
        if (Alerts.TempWarnC is < 40 or > 110)
        {
            Alerts.TempWarnC = 80;
        }

        Layout ??= "horizontal";
        Theme ??= "dark";
        AccentColor ??= "#4CC2FF";
        TemperatureUnit ??= "C";
        SettingsWindowTheme ??= "system";
        if (!GlobalShortcutCombination.TryParse(GlobalShortcut, out _)) GlobalShortcut = GlobalShortcutCombination.DefaultText;
        bool profilesChanged = NormalizeDisplayProfiles();
        NormalizeLastVisibleProfile();
        if (profilesChanged)
        {
            // Perfis padrão foram atualizados: se um deles estiver ativo, a configuração efetiva
            // precisa acompanhar a nova definição já nesta abertura.
            SelectDisplayProfile(ActiveDisplayProfile);
        }
    }

    /// <summary>Aplica um perfil e informa se o nome existia.</summary>
    public bool SelectDisplayProfile(string name)
    {
        DisplayProfile? profile = DisplayProfiles.Find(candidate => string.Equals(candidate.Name, name, StringComparison.Ordinal));
        if (profile is null)
        {
            return false;
        }

        ActiveDisplayProfile = profile.Name;
        Metrics = CloneMetrics(profile.Metrics);
        Layout = profile.Layout;
        Opacity = profile.Opacity;
        WindowX = profile.WindowX;
        WindowY = profile.WindowY;
        PositionMonitorDeviceName = profile.PositionMonitorDeviceName;
        PositionRelativeX = profile.PositionRelativeX;
        PositionRelativeY = profile.PositionRelativeY;
        PositionAnchor = profile.PositionAnchor;
        if (HasEnabledMetrics())
        {
            LastVisibleDisplayProfile = profile.Name;
        }
        return true;
    }

    /// <summary>Restaura o último perfil que continha métricas para tornar o widget visível novamente.</summary>
    public bool RestoreLastVisibleDisplayProfile()
    {
        NormalizeDisplayProfiles();
        DisplayProfile? profile = DisplayProfiles.Find(candidate =>
            candidate.Name == LastVisibleDisplayProfile && HasEnabledMetrics(candidate.Metrics));
        profile ??= DisplayProfiles.Find(candidate => HasEnabledMetrics(candidate.Metrics));
        return profile is not null && SelectDisplayProfile(profile.Name);
    }

    public bool HasEnabledMetrics() => HasEnabledMetrics(Metrics);

    /// <summary>
    /// Se um perfil pronto estiver ativo, preserva-o e começa a edição no perfil Personalizado.
    /// As opções efetivas já foram alteradas pela interface quando este método é chamado.
    /// </summary>
    public bool ActivateCustomDisplayProfile()
    {
        NormalizeDisplayProfiles();
        if (ActiveDisplayProfile == CustomDisplayProfileName)
        {
            return false;
        }

        DisplayProfile? custom = DisplayProfiles.Find(profile => profile.Name == CustomDisplayProfileName);
        if (custom is null)
        {
            custom = new DisplayProfile(CustomDisplayProfileName);
            DisplayProfiles.Add(custom);
        }

        custom.Metrics = CloneMetrics(Metrics);
        custom.Layout = Layout;
        custom.Opacity = Opacity;
        custom.WindowX = WindowX;
        custom.WindowY = WindowY;
        custom.PositionMonitorDeviceName = PositionMonitorDeviceName;
        custom.PositionRelativeX = PositionRelativeX;
        custom.PositionRelativeY = PositionRelativeY;
        custom.PositionAnchor = PositionAnchor;
        ActiveDisplayProfile = CustomDisplayProfileName;
        return true;
    }

    /// <summary>Guarda no perfil ativo as opções que o usuário acabou de editar.</summary>
    public void CaptureActiveDisplayProfile(bool includePosition = true)
    {
        NormalizeDisplayProfiles();
        DisplayProfile profile = DisplayProfiles.Find(candidate => candidate.Name == ActiveDisplayProfile) ?? DisplayProfiles[0];
        ActiveDisplayProfile = profile.Name;
        if (HasEnabledMetrics())
        {
            profile.Metrics = CloneMetrics(Metrics);
            profile.Layout = Layout;
            profile.Opacity = Opacity;
            LastVisibleDisplayProfile = profile.Name;
        }
        if (includePosition)
        {
            profile.WindowX = WindowX;
            profile.WindowY = WindowY;
            profile.PositionMonitorDeviceName = PositionMonitorDeviceName;
            profile.PositionRelativeX = PositionRelativeX;
            profile.PositionRelativeY = PositionRelativeY;
            profile.PositionAnchor = PositionAnchor;
        }
    }

    private bool NormalizeDisplayProfiles()
    {
        bool changed = false;
        DisplayProfiles ??= [];
        DisplayProfiles.RemoveAll(profile => profile is null || string.IsNullOrWhiteSpace(profile.Name));
        foreach (DisplayProfile profile in DisplayProfiles)
        {
            profile.Normalize();
        }

        if (DisplayProfiles.Count == 0)
        {
            DisplayProfiles.Add(CreateStandardProfile());
            DisplayProfiles.Add(CreateCompleteProfile());
            DisplayProfiles.Add(CreateCompactProfile());

            // Arquivos anteriores aos perfis guardavam a posição somente no estado efetivo.
            // Ao criar os presets pela primeira vez, transfere essa posição para o perfil ativo
            // antes de ele ser aplicado, evitando que uma importação perca o local escolhido.
            DisplayProfile? active = DisplayProfiles.Find(profile => profile.Name == ActiveDisplayProfile);
            if (active is not null)
            {
                CopyPositionToProfile(active);
            }
            changed = true;
        }

        // Renomeia e corrige os perfis da primeira iteração. A migração preserva as posições já
        // escolhidas para que o widget não volte inesperadamente para outro canto da tela.
        if (DisplayProfilesVersion < CurrentDisplayProfilesVersion)
        {
            RenameBuiltinProfile("Trabalho", "Padrão");
            RenameBuiltinProfile("Jogos", "Completo");
            ActiveDisplayProfile = ActiveDisplayProfile switch
            {
                "Trabalho" => "Padrão",
                "Jogos" => "Completo",
                _ => ActiveDisplayProfile,
            };

            // Até a versão 5, as edições eram gravadas diretamente nos perfis prontos. Se a
            // configuração ativa não corresponde mais ao preset, ela passa a ser Personalizado.
            if (DisplayProfilesVersion < 6)
            {
                PreserveCustomizedActiveProfile();
            }

            ReplaceBuiltinProfile("Padrão", CreateStandardProfile());
            ReplaceBuiltinProfile("Completo", CreateCompleteProfile());
            ReplaceBuiltinProfile("Compacto", CreateCompactProfile());
            DisplayProfilesVersion = CurrentDisplayProfilesVersion;
            changed = true;
        }

        if (DisplayProfiles.Find(profile => profile.Name == ActiveDisplayProfile) is null)
        {
            ActiveDisplayProfile = DisplayProfiles[0].Name;
        }

        return changed;
    }

    private void NormalizeLastVisibleProfile()
    {
        DisplayProfile? active = DisplayProfiles.Find(profile => profile.Name == ActiveDisplayProfile);
        if (active is not null && HasEnabledMetrics(active.Metrics))
        {
            LastVisibleDisplayProfile = active.Name;
            return;
        }

        DisplayProfile? last = DisplayProfiles.Find(profile => profile.Name == LastVisibleDisplayProfile);
        if (last is not null && HasEnabledMetrics(last.Metrics))
        {
            return;
        }

        DisplayProfile? fallback = DisplayProfiles.Find(profile => HasEnabledMetrics(profile.Metrics));
        if (fallback is not null)
        {
            LastVisibleDisplayProfile = fallback.Name;
        }
    }

    private static bool HasEnabledMetrics(List<MetricSetting> metrics) => metrics.Exists(metric => metric.Enabled);

    private void PreserveCustomizedActiveProfile()
    {
        DisplayProfile? active = DisplayProfiles.Find(profile => profile.Name == ActiveDisplayProfile);
        if (active is null || active.Name == CustomDisplayProfileName)
        {
            return;
        }

        DisplayProfile preset = active.Name switch
        {
            "Padrão" => CreateStandardProfile(),
            "Completo" => CreateCompleteProfile(),
            "Compacto" => CreateCompactProfile(),
            _ => active,
        };

        preset.Normalize();

        if (SamePresentation(active, preset))
        {
            return;
        }

        DisplayProfile custom = active.Clone();
        custom.Name = CustomDisplayProfileName;
        DisplayProfile? existing = DisplayProfiles.Find(profile => profile.Name == CustomDisplayProfileName);
        if (existing is null)
        {
            DisplayProfiles.Add(custom);
        }
        else
        {
            existing.Metrics = custom.Metrics;
            existing.Layout = custom.Layout;
            existing.Opacity = custom.Opacity;
            existing.WindowX = custom.WindowX;
            existing.WindowY = custom.WindowY;
            existing.PositionMonitorDeviceName = custom.PositionMonitorDeviceName;
            existing.PositionRelativeX = custom.PositionRelativeX;
            existing.PositionRelativeY = custom.PositionRelativeY;
            existing.PositionAnchor = custom.PositionAnchor;
        }

        ActiveDisplayProfile = CustomDisplayProfileName;
    }

    private static bool SamePresentation(DisplayProfile left, DisplayProfile right)
    {
        if (!string.Equals(left.Layout, right.Layout, StringComparison.Ordinal)
            || Math.Abs(left.Opacity - right.Opacity) > 0.001
            || left.Metrics.Count != right.Metrics.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Metrics.Count; index++)
        {
            MetricSetting a = left.Metrics[index];
            MetricSetting b = right.Metrics[index];
            if (a.Id != b.Id || a.Enabled != b.Enabled || a.Unit != b.Unit)
            {
                return false;
            }
        }

        return true;
    }

    private DisplayProfile CreateStandardProfile() => new("Padrão")
    {
        Metrics = CreateConsumptionMetrics(),
        Layout = Layout,
        Opacity = Opacity,
        WindowX = WindowX,
        WindowY = WindowY,
        PositionMonitorDeviceName = PositionMonitorDeviceName,
        PositionRelativeX = PositionRelativeX,
        PositionRelativeY = PositionRelativeY,
        PositionAnchor = PositionAnchor,
    };

    private static DisplayProfile CreateCompleteProfile()
    {
        // A seleção é uma ação explícita do usuário: este é o perfil de leitura completa, que
        // habilita temperaturas e, portanto, pode carregar a LHM conforme a regra de demanda.
        return new DisplayProfile("Completo")
        {
            Metrics = CreateDefaultMetrics(),
            Opacity = 1.0,
        };
    }

    private static DisplayProfile CreateCompactProfile() => new("Compacto")
    {
        // Acompanhamento mínimo e discreto: deixa somente os dois indicadores que não exigem
        // sensores adicionais nem biblioteca de hardware.
        Metrics = CreateConsumptionMetrics(cpuAndRamOnly: true),
        Opacity = 1.0,
    };

    private static List<MetricSetting> CreateConsumptionMetrics(bool cpuAndRamOnly = false)
    {
        List<MetricSetting> metrics = CreateDefaultMetrics();
        foreach (MetricSetting metric in metrics)
        {
            metric.Enabled = metric.Id switch
            {
                MetricIds.CpuUsage => true,
                MetricIds.GpuUsage => !cpuAndRamOnly,
                MetricIds.RamUsage => true,
                _ => false,
            };
        }

        return metrics;
    }

    private void ReplaceBuiltinProfile(string name, DisplayProfile replacement)
    {
        DisplayProfile? existing = DisplayProfiles.Find(profile => profile.Name == name);
        if (existing is null)
        {
            DisplayProfiles.Add(replacement);
            return;
        }

        int? windowX = existing.WindowX;
        int? windowY = existing.WindowY;
        string? positionMonitorDeviceName = existing.PositionMonitorDeviceName;
        double? positionRelativeX = existing.PositionRelativeX;
        double? positionRelativeY = existing.PositionRelativeY;
        string? positionAnchor = existing.PositionAnchor;
        existing.Metrics = replacement.Metrics;
        existing.Layout = replacement.Layout;
        existing.Opacity = replacement.Opacity;
        existing.WindowX = windowX;
        existing.WindowY = windowY;
        existing.PositionMonitorDeviceName = positionMonitorDeviceName;
        existing.PositionRelativeX = positionRelativeX;
        existing.PositionRelativeY = positionRelativeY;
        existing.PositionAnchor = positionAnchor;
    }

    private void CopyPositionToProfile(DisplayProfile profile)
    {
        profile.WindowX = WindowX;
        profile.WindowY = WindowY;
        profile.PositionMonitorDeviceName = PositionMonitorDeviceName;
        profile.PositionRelativeX = PositionRelativeX;
        profile.PositionRelativeY = PositionRelativeY;
        profile.PositionAnchor = PositionAnchor;
    }

    private void RenameBuiltinProfile(string oldName, string newName)
    {
        DisplayProfile? existing = DisplayProfiles.Find(profile => profile.Name == oldName);
        if (existing is not null && DisplayProfiles.Find(profile => profile.Name == newName) is null)
        {
            existing.Name = newName;
        }
    }

    private static List<DisplayProfile> CloneProfiles(List<DisplayProfile> profiles)
    {
        var copy = new List<DisplayProfile>(profiles.Count);
        foreach (DisplayProfile profile in profiles)
        {
            copy.Add(profile.Clone());
        }

        return copy;
    }

    private static bool IsValidRelative(double? value) => value is >= 0 and <= 1;
}
