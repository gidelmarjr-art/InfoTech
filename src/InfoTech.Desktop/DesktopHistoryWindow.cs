using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using InfoTech.History;

namespace InfoTech;

/// <summary>Resumo temporário do histórico; não cria leituras nem mantém dados fora do widget.</summary>
internal sealed class DesktopHistoryWindow : Window
{
    private readonly TextBlock _subtitle = new() { Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock[,] _values = new TextBlock[5, 3];

    public DesktopHistoryWindow(HistorySummary summary)
    {
        Title = "Histórico recente — InfoTech";
        Width = 560;
        Height = 390;
        MinWidth = 440;
        MinHeight = 310;
        Background = new SolidColorBrush(Color.Parse("#202020"));

        var panel = new StackPanel { Spacing = 12, Margin = new Thickness(28) };
        panel.Children.Add(new TextBlock { Text = "Histórico recente", FontSize = 30, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(_subtitle);
        panel.Children.Add(CreateTable());
        panel.Children.Add(new TextBlock { Text = "O resumo é mantido somente em memória e é apagado ao fechar o widget.", Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap });
        var close = new Button { Content = "Fechar", Padding = new Thickness(16, 8), HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => Close();
        panel.Children.Add(close);
        Content = panel;
        UpdateSummary(summary);
    }

    public void UpdateSummary(HistorySummary summary)
    {
        _subtitle.Text = $"Últimos cinco minutos · {summary.SampleCount} leituras em memória";
        MetricHistoryValue[] values = [summary.Cpu, summary.Gpu, summary.Ram, summary.CpuTemperature, summary.GpuTemperature];
        for (int row = 0; row < values.Length; row++)
        {
            string suffix = row >= 3 ? " °C" : " %";
            _values[row, 0].Text = Format(values[row], value => value.Minimum, suffix);
            _values[row, 1].Text = Format(values[row], value => value.Maximum, suffix);
            _values[row, 2].Text = Format(values[row], value => value.Average, suffix);
        }
    }

    private Control CreateTable()
    {
        var table = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,80,80,80"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,Auto"),
            Background = new SolidColorBrush(Color.Parse("#2B2B2B")),
            Margin = new Thickness(0, 6),
        };
        string[] headers = ["Métrica", "Mínimo", "Máximo", "Média"];
        for (int column = 0; column < headers.Length; column++) AddCell(table, headers[column], 0, column, true);
        string[] metrics = ["Uso da CPU", "Uso da GPU", "Uso da RAM", "Temperatura da CPU", "Temperatura da GPU"];
        for (int row = 0; row < metrics.Length; row++)
        {
            AddCell(table, metrics[row], row + 1, 0, false);
            for (int column = 0; column < 3; column++)
            {
                TextBlock value = AddCell(table, "—", row + 1, column + 1, false);
                _values[row, column] = value;
            }
        }
        return table;
    }

    private static TextBlock AddCell(Grid table, string text, int row, int column, bool header)
    {
        var block = new TextBlock
        {
            Text = text,
            Margin = new Thickness(14, 8),
            FontWeight = header ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = header ? Brushes.White : Brushes.LightGray,
        };
        Grid.SetRow(block, row);
        Grid.SetColumn(block, column);
        table.Children.Add(block);
        return block;
    }

    private static string Format(MetricHistoryValue value, System.Func<MetricHistoryValue, float> select, string suffix) => value.HasData
        ? select(value).ToString("0", CultureInfo.InvariantCulture) + suffix
        : "—";
}
