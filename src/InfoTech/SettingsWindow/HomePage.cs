using System;
using System.Collections.Generic;
using InfoTech.Sensors;
using InfoTech.Settings;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>Início: prévia do widget e atalhos para as outras seções (RF-12).</summary>
internal sealed class HomePage : SettingsPage
{
    private readonly SettingsCard _metricsCard;
    private readonly SettingsCard _appearanceCard;

    public HomePage(SettingsSession session, Action<int> navigate)
        : base("Início", session)
    {
        Controls.Add(new WidgetPreview(session));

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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Session.Changed -= UpdateSummaries;
        }

        base.Dispose(disposing);
    }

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
    }
}
