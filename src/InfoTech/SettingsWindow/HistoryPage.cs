using System;
using System.Linq;
using System.Windows.Forms;
using InfoTech.Settings;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>
/// Explica e dá acesso ao histórico que reside no widget. Não duplica sensores nem tenta copiar o buffer
/// para este processo temporário de Configurações.
/// </summary>
internal sealed class HistoryPage : SettingsPage
{
    private readonly SettingsCard _windowCard;
    private readonly SettingsCard _metricsCard;
    private readonly SettingsCard _liveCard;

    public HistoryPage(SettingsSession session)
        : base("Histórico", session)
    {
        AddSection("Resumo ao vivo");
        var openButton = new Button
        {
            Text = "Abrir resumo",
            AutoSize = true,
            FlatStyle = FlatStyle.System,
            Cursor = Cursors.Hand,
            AccessibleName = "Abrir resumo ao vivo do histórico",
            AccessibleDescription = "Abre no widget as estatísticas recentes atualizadas a cada leitura.",
        };
        openButton.Click += (_, _) => OpenLiveSummary();
        _liveCard = AddCard(
            FluentIcons.Chart,
            "Estatísticas recentes",
            "Mínimo, máximo e média atualizados junto com as leituras do widget.",
            openButton);

        AddSection("Cobertura");
        _windowCard = AddCard(FluentIcons.Clock, string.Empty, string.Empty);
        _metricsCard = AddCard(FluentIcons.Monitor, string.Empty, string.Empty);

        AddSection("Leveza e privacidade");
        AddCard(
            FluentIcons.Info,
            "Somente em memória",
            "Não grava arquivos, não cria gráficos contínuos e é limpo ao fechar o widget.");
        AddCard(
            FluentIcons.Processing,
            "Sem leituras duplicadas",
            "A tela usa o mesmo snapshot já coletado pelo widget; Configurações não inicia sensores extras.");

        session.Changed += RefreshDetails;
        RefreshDetails();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Session.Changed -= RefreshDetails;
        }

        base.Dispose(disposing);
    }

    private void OpenLiveSummary()
    {
        bool opened = Program.TryShowExistingHistory();
        _liveCard.Description = opened
            ? "Resumo aberto no widget. Ele recebe novas amostras sem criar polling adicional."
            : "O widget não está em execução. Abra o InfoTech para ver o resumo ao vivo.";
        _liveCard.DescriptionIsWarning = !opened;
        _liveCard.DescriptionIsAccent = opened;
    }

    private void RefreshDetails()
    {
        AppSettings settings = Session.Settings;
        int maximumSamples = Math.Max(1, (5 * 60 * 1000) / settings.UpdateIntervalMs);
        _windowCard.Title = "Janela de análise";
        _windowCard.Description = $"Até 5 minutos · uma leitura a cada {FormatSeconds(settings.UpdateIntervalMs)} · até {maximumSamples} amostras";

        string metrics = string.Join(", ", settings.Metrics
            .Where(metric => metric.Enabled)
            .Select(metric => MetricsPage.ShortName(metric.Id)));
        _metricsCard.Title = "Métricas incluídas";
        _metricsCard.Description = string.IsNullOrEmpty(metrics)
            ? "Nenhuma métrica ativa; o histórico começará quando uma for ligada."
            : metrics;
        _metricsCard.DescriptionIsWarning = string.IsNullOrEmpty(metrics);
    }

    private static string FormatSeconds(int intervalMs) => intervalMs == 1_000
        ? "1 segundo"
        : $"{intervalMs / 1_000} segundos";
}
