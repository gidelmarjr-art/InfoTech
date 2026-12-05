using System;
using System.Collections.Generic;
using System.Windows.Forms;
using InfoTech.Sensors;
using InfoTech.Settings;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>Métricas: quais aparecem no widget e em que ordem (RF-13).</summary>
internal sealed class MetricsPage : SettingsPage
{
    private readonly List<SettingsCard> _metricCards = new();
    private readonly SettingsCard _visibilityCard;
    private readonly Button _showWidgetButton;
    private int _firstCardIndex;

    public MetricsPage(SettingsSession session)
        : base("Métricas", session)
    {
        AddSection("Métricas exibidas · todas as opções ficam disponíveis");
        _showWidgetButton = new Button
        {
            Text = "Mostrar widget",
            AutoSize = true,
            FlatStyle = FlatStyle.System,
            Cursor = Cursors.Hand,
            Visible = false,
        };
        _showWidgetButton.Click += (_, _) => RestoreLastVisibleProfile();
        _visibilityCard = AddCard(
            FluentIcons.Info,
            string.Empty,
            string.Empty,
            _showWidgetButton);
        session.Changed += UpdateWidgetVisibilityFeedback;
        UpdateWidgetVisibilityFeedback();
        _firstCardIndex = Controls.Count;
        BuildMetricCards();

        AddSection("Opções");
        MetricSetting ram = session.Settings.Metrics.Find(m => m.Id == MetricIds.RamUsage)!;
        bool gb = string.Equals(ram.Unit, MetricSetting.UnitGigabytes, StringComparison.OrdinalIgnoreCase);
        AddCard(
            FluentIcons.Memory,
            "Unidade da RAM",
            "Porcentagem da memória em uso ou quantidade usada em GB",
            CreateDisplayCombo(["Porcentagem (%)", "Gigabytes (GB)"], gb ? 1 : 0,
                index => ram.Unit = index == 1 ? MetricSetting.UnitGigabytes : MetricSetting.UnitPercent));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Session.Changed -= UpdateWidgetVisibilityFeedback;
        }

        base.Dispose(disposing);
    }

    public static string ShortName(string id) => id switch
    {
        MetricIds.CpuUsage => "CPU %",
        MetricIds.CpuTemp => "temperatura da CPU",
        MetricIds.GpuUsage => "GPU %",
        MetricIds.GpuTemp => "temperatura da GPU",
        MetricIds.RamUsage => "RAM",
        _ => id,
    };

    private static (string Glyph, string Title, string Description) Describe(string id) => id switch
    {
        MetricIds.CpuUsage => (FluentIcons.Processing, "Uso da CPU", "Porcentagem de uso do processador"),
        MetricIds.CpuTemp => (FluentIcons.Thermometer, "Temperatura da CPU", CpuTemperatureSupport.IsPawnIoInstalled()
            ? "Requer executar como administrador"
            : "Requer o driver PawnIO e administrador"),
        MetricIds.GpuUsage => (FluentIcons.Gpu, "Uso da GPU", "Motor de GPU mais ocupado"),
        MetricIds.GpuTemp => (FluentIcons.Thermometer, "Temperatura da GPU", "Usa um pouco mais de memória"),
        MetricIds.RamUsage => (FluentIcons.Memory, "Uso da RAM", "Memória física em uso"),
        _ => (FluentIcons.Chart, id, "Métrica desconhecida"),
    };

    /// <summary>Recria os cartões na ordem atual da lista (chamado ao mover uma métrica).</summary>
    private void BuildMetricCards()
    {
        SuspendLayout();

        foreach (SettingsCard old in _metricCards)
        {
            Controls.Remove(old);
            old.Dispose();
        }

        _metricCards.Clear();

        List<MetricSetting> metrics = Session.Settings.Metrics;
        for (int i = 0; i < metrics.Count; i++)
        {
            MetricSetting metric = metrics[i];
            int index = i;
            (string glyph, string title, string description) = Describe(metric.Id);

            var up = new IconButton(FluentIcons.ChevronUp, "Mover para cima") { Enabled = i > 0 };
            var down = new IconButton(FluentIcons.ChevronDown, "Mover para baixo") { Enabled = i < metrics.Count - 1 };
            up.Click += (_, _) => MoveMetric(index, -1);
            down.Click += (_, _) => MoveMetric(index, +1);

            ToggleSwitch toggle = CreateDisplayToggle(metric.Enabled, on => metric.Enabled = on);
            toggle.Margin = new Padding(12, 2, 0, 0);

            var card = new SettingsCard(glyph, title, description, CreateRow(up, down, toggle));
            if (metric.Id == MetricIds.CpuTemp && !CpuTemperatureSupport.IsPawnIoInstalled())
            {
                card.DescriptionIsWarning = true;
            }

            Controls.Add(card);
            Controls.SetChildIndex(card, _firstCardIndex + i);
            _metricCards.Add(card);
        }

        ResumeLayout();
    }

    private void MoveMetric(int index, int delta)
    {
        List<MetricSetting> metrics = Session.Settings.Metrics;
        int target = index + delta;
        if (target < 0 || target >= metrics.Count)
        {
            return;
        }

        (metrics[index], metrics[target]) = (metrics[target], metrics[index]);
        Session.CommitDisplayChange();

        // Recria depois do clique terminar (o botão clicado é descartado na reconstrução).
        BeginInvoke(BuildMetricCards);
    }

    private void UpdateWidgetVisibilityFeedback()
    {
        bool empty = !Session.Settings.HasEnabledMetrics();
        _showWidgetButton.Visible = empty;
        _visibilityCard.Title = empty
            ? "Widget oculto automaticamente"
            : $"Perfil atual: {Session.Settings.ActiveDisplayProfile}";
        _visibilityCard.Description = empty
            ? "Nenhuma métrica está ligada. Ative uma opção ou restaure o último perfil exibido."
            : "Ao alterar métricas ou a ordem, suas escolhas são salvas em Personalizado.";
        if (empty)
        {
            _visibilityCard.DescriptionIsWarning = true;
        }
        else
        {
            _visibilityCard.DescriptionIsAccent = true;
        }
        _visibilityCard.PerformLayout();
    }

    private void RestoreLastVisibleProfile()
    {
        if (!Session.RestoreLastVisibleDisplayProfile())
        {
            return;
        }

        // A reconstrução ocorre após o clique terminar para que todos os toggles reflitam o
        // perfil restaurado sem descartar o controle enquanto ele ainda recebe o evento.
        BeginInvoke(() =>
        {
            if (FindForm() is SettingsForm form)
            {
                form.RefreshDisplayPages();
            }
        });
    }
}
