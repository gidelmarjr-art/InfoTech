using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using InfoTech.SettingsWindow;

namespace InfoTech.History;

/// <summary>
/// Diálogo temporário do processo do widget. Atualiza somente quando uma leitura existente chega,
/// sem timer próprio, consulta extra de sensores ou persistência.
/// </summary>
internal sealed class HistorySummaryDialog : Form
{
    private readonly OverlayForm _overlay;
    private readonly Label _description;
    private readonly Label[] _minimumLabels = new Label[5];
    private readonly Label[] _maximumLabels = new Label[5];
    private readonly Label[] _averageLabels = new Label[5];

    private HistorySummaryDialog(OverlayForm overlay)
    {
        _overlay = overlay;
        SettingsTheme.Apply(SettingsTheme.ResolveDark(overlay.SettingsWindowTheme));

        Text = "Histórico recente — InfoTech";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(560, 390);
        ClientSize = new Size(620, 410);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = SettingsTheme.Window;
        ForeColor = SettingsTheme.Text;
        Font = SettingsTheme.Body;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        AccessibleName = "Histórico recente";
        AccessibleDescription = "Resumo atualizado a cada nova leitura do widget, mantido apenas em memória nos últimos cinco minutos.";

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(28, 22, 28, 22),
            BackColor = SettingsTheme.Window,
            TabStop = false,
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Histórico recente",
            Font = SettingsTheme.PageTitle,
            ForeColor = SettingsTheme.Text,
            Margin = new Padding(8, 0, 8, 0),
        }, 0, 0);

        _description = new Label
        {
            AutoSize = true,
            Font = SettingsTheme.Caption,
            ForeColor = SettingsTheme.SubText,
            Margin = new Padding(10, 0, 8, 16),
            AccessibleName = "Estado do histórico",
        };
        root.Controls.Add(_description, 0, 1);
        root.Controls.Add(CreateTable(), 0, 2);

        var footer = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0, 14, 0, 0),
            Padding = Padding.Empty,
            BackColor = SettingsTheme.Window,
            TabStop = false,
        };
        var closeButton = new Button
        {
            Text = "Fechar",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 3, 10, 3),
            DialogResult = DialogResult.Cancel,
            AccessibleName = "Fechar histórico",
        };
        footer.Controls.Add(closeButton);
        root.Controls.Add(footer, 0, 3);

        Controls.Add(root);
        CancelButton = closeButton;
        Shown += OnShown;
        FormClosed += OnFormClosed;
        UpdateSummary(overlay.CreateHistorySummary());
    }

    public static void Show(OverlayForm overlay)
    {
        using var dialog = new HistorySummaryDialog(overlay);
        dialog.ShowDialog(overlay);
    }

    private TableLayoutPanel CreateTable()
    {
        var table = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(12),
            Margin = Padding.Empty,
            BackColor = SettingsTheme.Card,
            AccessibleName = "Resumo de métricas",
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        AddHeader(table, "Métrica", 0);
        AddHeader(table, "Mínimo", 1);
        AddHeader(table, "Máximo", 2);
        AddHeader(table, "Média", 3);
        AddMetricRow(table, 0, "Uso da CPU");
        AddMetricRow(table, 1, "Uso da GPU");
        AddMetricRow(table, 2, "Uso da RAM");
        AddMetricRow(table, 3, "Temperatura da CPU");
        AddMetricRow(table, 4, "Temperatura da GPU");
        return table;
    }

    private void OnShown(object? sender, EventArgs e)
    {
        _overlay.HistoryUpdated += UpdateSummary;
        Activate();
        BringToFront();
    }

    private void OnFormClosed(object? sender, FormClosedEventArgs e) => _overlay.HistoryUpdated -= UpdateSummary;

    private void UpdateSummary(HistorySummary summary)
    {
        _description.Text = summary.SampleCount == 0
            ? "Aguardando as primeiras leituras do widget."
            : $"Últimos cinco minutos · {summary.SampleCount} leituras em memória · atualização ao vivo";

        UpdateRow(0, summary.Cpu, "%");
        UpdateRow(1, summary.Gpu, "%");
        UpdateRow(2, summary.Ram, "%");
        UpdateRow(3, summary.CpuTemperature, "°C");
        UpdateRow(4, summary.GpuTemperature, "°C");
    }

    private void UpdateRow(int index, MetricHistoryValue value, string unit)
    {
        _minimumLabels[index].Text = Format(value.Minimum, unit, value.HasData);
        _maximumLabels[index].Text = Format(value.Maximum, unit, value.HasData);
        _averageLabels[index].Text = Format(value.Average, unit, value.HasData);
    }

    private static void AddHeader(TableLayoutPanel table, string text, int column)
    {
        table.Controls.Add(new Label
        {
            AutoSize = true,
            Text = text,
            Font = SettingsTheme.Section,
            ForeColor = SettingsTheme.SubText,
            Margin = new Padding(8, 4, 8, 8),
        }, column, 0);
    }

    private void AddMetricRow(TableLayoutPanel table, int metricIndex, string name)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(CreateCell(name, SettingsTheme.Text), 0, row);
        _minimumLabels[metricIndex] = CreateCell("—", SettingsTheme.SubText);
        _maximumLabels[metricIndex] = CreateCell("—", SettingsTheme.SubText);
        _averageLabels[metricIndex] = CreateCell("—", SettingsTheme.Text);
        table.Controls.Add(_minimumLabels[metricIndex], 1, row);
        table.Controls.Add(_maximumLabels[metricIndex], 2, row);
        table.Controls.Add(_averageLabels[metricIndex], 3, row);
    }

    private static Label CreateCell(string text, Color color) => new()
    {
        AutoSize = true,
        Text = text,
        ForeColor = color,
        Margin = new Padding(8, 5, 8, 5),
    };

    private static string Format(float value, string unit, bool hasData) => hasData
        ? $"{value.ToString("0", CultureInfo.InvariantCulture)} {unit}"
        : "—";
}
