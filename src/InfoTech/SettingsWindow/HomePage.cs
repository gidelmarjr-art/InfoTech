using System;
using System.Collections.Generic;
using System.Threading;
using InfoTech.Sensors;
using InfoTech.Settings;
using InfoTech.Ui;
using InfoTech.Updates;

namespace InfoTech.SettingsWindow;

/// <summary>Início: prévia do widget e atalhos para as outras seções (RF-12).</summary>
internal sealed class HomePage : SettingsPage
{
    private readonly SettingsCard _metricsCard;
    private readonly SettingsCard _appearanceCard;
    private readonly SettingsCard _updateCard;
    private readonly List<SettingsCard> _profileCards = new();
    private readonly CancellationTokenSource _updateCancellation = new();
    private UpdateRelease? _availableUpdate;

    public HomePage(SettingsSession session, Action<int> navigate)
        : base("Início", session)
    {
        Controls.Add(new WidgetPreview(session));

        AddSection("Perfis de exibição");
        foreach (DisplayProfile profile in session.Settings.DisplayProfiles)
        {
            string name = profile.Name;
            SettingsCard card = AddCard(FluentIcons.Monitor, name, string.Empty, onClick: () => SelectProfile(name));
            _profileCards.Add(card);
        }

        AddSection("Atualizações");
        _updateCard = AddCard(
            FluentIcons.Update,
            "Procurando atualizações…",
            "A consulta acontece uma vez enquanto esta janela está aberta.",
            onClick: OpenOrRetryUpdate);
        _updateCard.DescriptionIsAccent = true;

        AddSection("Personalizar");
        _metricsCard = AddCard(FluentIcons.Chart, "Métricas", string.Empty, onClick: () => navigate(SettingsForm.MetricsSection));
        _appearanceCard = AddCard(FluentIcons.Color, "Aparência", string.Empty, onClick: () => navigate(SettingsForm.AppearanceSection));
        AddCard(FluentIcons.Settings, "Comportamento", "Sempre visível, travar, ignorar o mouse, inicialização",
            onClick: () => navigate(SettingsForm.BehaviorSection));

        if (session.Settings.Metrics.Exists(m => m.Id == MetricIds.CpuTemp && m.Enabled)
            && !CpuTemperatureSupport.IsPawnIoInstalled())
        {
            SettingsCard warning = AddCard(
                FluentIcons.Warning,
                "Temperatura da CPU indisponível",
                "Instale o driver PawnIO e use \"Reiniciar como administrador\". Detalhes em Sobre.",
                onClick: () => navigate(SettingsForm.AboutSection));
            warning.DescriptionIsWarning = true;
        }

        session.Changed += UpdateSummaries;
        UpdateSummaries();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        BeginInvoke(CheckForUpdatesAsync);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Session.Changed -= UpdateSummaries;
            _updateCancellation.Cancel();
            _updateCancellation.Dispose();
        }

        base.Dispose(disposing);
    }

    private async void CheckForUpdatesAsync()
    {
        _availableUpdate = null;
        _updateCard.Title = "Procurando atualizações…";
        _updateCard.Description = "A consulta acontece uma vez enquanto esta janela está aberta.";
        _updateCard.DescriptionIsAccent = true;

        UpdateCheckResult result = await UpdateService.CheckAsync(_updateCancellation.Token);
        if (IsDisposed || _updateCancellation.IsCancellationRequested)
        {
            return;
        }

        if (result.Status == UpdateCheckStatus.Available && result.Release is UpdateRelease release)
        {
            _availableUpdate = release;
            _updateCard.Title = $"Atualização {FormatVersion(release.Version)} disponível";
            _updateCard.Description = "Clique para ver novidades e escolher quando baixar.";
            _updateCard.DescriptionIsAccent = true;
            return;
        }

        _updateCard.DescriptionIsAccent = false;
        (_updateCard.Title, _updateCard.Description) = result.Status switch
        {
            UpdateCheckStatus.UpToDate => ("InfoTech está atualizado", "Você já usa a versão mais recente."),
            UpdateCheckStatus.NoRelease => ("Nenhuma atualização publicada", "Tente novamente quando houver uma nova Release."),
            _ => ("Não foi possível verificar atualizações", "Clique para tentar novamente."),
        };
    }

    private void OpenOrRetryUpdate()
    {
        if (_availableUpdate is UpdateRelease release)
        {
            UpdateDialog.ShowAvailable(this, release);
            return;
        }

        CheckForUpdatesAsync();
    }

    private static string FormatVersion(Version version) => $"{version.Major}.{version.Minor}.{version.Build}";

    private void UpdateSummaries()
    {
        AppSettings s = Session.Settings;

        var names = new List<string>();
        foreach (MetricSetting metric in s.Metrics)
        {
            if (metric.Enabled)
            {
                names.Add(MetricsPage.ShortName(metric.Id));
            }
        }

        _metricsCard.Description = names.Count == 0 ? "Nenhuma métrica ligada" : "Exibindo: " + string.Join(", ", names);

        string layout = s.Layout == "vertical" ? "Vertical" : "Horizontal";
        string theme = s.Theme switch { "light" => "claro", "system" => "do sistema", _ => "escuro" };
        int opacity = (int)Math.Round(s.Opacity * 100);
        _appearanceCard.Description = $"{layout}, tema {theme}, opacidade {opacity}%";

        foreach (SettingsCard card in _profileCards)
        {
            DisplayProfile? profile = s.DisplayProfiles.Find(candidate => candidate.Name == card.Title);
            if (profile is null)
            {
                continue;
            }

            string selected = profile.Name == s.ActiveDisplayProfile ? " · em uso" : string.Empty;
            card.Description = ProfileSummary(profile) + selected;
            card.DescriptionIsAccent = profile.Name == s.ActiveDisplayProfile;
        }
    }

    private void SelectProfile(string name)
    {
        Session.SelectDisplayProfile(name);
    }

    private static string ProfileSummary(DisplayProfile profile) => profile.Name switch
    {
        "Padrão" => "CPU, GPU e RAM · consumo diário, sem temperaturas",
        "Completo" => "CPU, GPU, RAM e temperaturas · leitura completa · 100%",
        "Compacto" => "CPU e RAM · menor espaço e sem sensores adicionais · 100%",
        AppSettings.CustomDisplayProfileName => "Suas métricas e preferências de exibição",
        _ => $"{profile.Metrics.FindAll(metric => metric.Enabled).Count} métricas · {(int)Math.Round(profile.Opacity * 100)}%",
    };
}
