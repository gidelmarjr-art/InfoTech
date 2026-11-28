using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using InfoTech.Sensors;
using InfoTech.Settings;
using InfoTech.Ui;

namespace InfoTech.Rendering;

/// <summary>
/// Layout e desenho do conteúdo do widget, compartilhado entre o widget (<c>OverlayForm</c>) e a prévia
/// da janela de configurações. Tudo que é caro (fontes, medidas, grupos) é feito em <see cref="Configure"/>,
/// chamado só na abertura, ao mudar as configurações ou o DPI. <see cref="Update"/> e
/// <see cref="Paint"/> não alocam nada (regra de desempenho 5).
/// </summary>
internal sealed class WidgetRenderer : IDisposable
{
    public const string Unavailable = "—";

    private const float BaseFontPx = 13f;

    private static readonly Color DarkBackground = Color.FromArgb(28, 28, 28);
    private static readonly Color DarkValue = Color.FromArgb(240, 240, 240);
    private static readonly Color LightBackground = Color.FromArgb(243, 243, 243);
    private static readonly Color LightValue = Color.FromArgb(26, 26, 26);
    private static readonly Color DefaultAccent = Color.FromArgb(0x4C, 0xC2, 0xFF);
    private static readonly Color WarningColor = Color.FromArgb(0xFF, 0x5F, 0x5F);

    private const TextFormatFlags LabelFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left;

    private const TextFormatFlags ValueFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Right;

    private MetricGroup[] _groups = [];
    private Font? _labelFont;
    private Font? _valueFont;
    private Color _labelColor = DefaultAccent;
    private Color _valueColor = DarkValue;
    private bool _useFahrenheit;
    private int _warnCelsius = 80;

    /// <summary>Tamanho necessário para o conteúdo, em pixels do dispositivo.</summary>
    public Size Size { get; private set; }

    public Color BackgroundColor { get; private set; } = DarkBackground;

    /// <summary>Monta grupos, fontes, cores e posições a partir das configurações.</summary>
    public void Configure(AppSettings settings, int dpi)
    {
        _useFahrenheit = string.Equals(settings.TemperatureUnit, "F", StringComparison.OrdinalIgnoreCase);
        _warnCelsius = settings.Alerts.TempWarnC;
        _labelColor = ParseColor(settings.AccentColor, DefaultAccent);

        // "system": segue o modo claro/escuro do Windows (o widget é avisado quando ele muda).
        bool light = settings.Theme switch
        {
            "light" => true,
            "system" => !WindowsTheme.AppsUseDarkTheme(),
            _ => false,
        };
        BackgroundColor = light ? LightBackground : DarkBackground;
        _valueColor = light ? LightValue : DarkValue;

        _groups = BuildGroups(settings);

        _labelFont?.Dispose();
        _valueFont?.Dispose();
        float fontPx = BaseFontPx * (dpi / 96f) * (float)settings.FontScale;
        _labelFont = new Font("Segoe UI", fontPx, FontStyle.Regular, GraphicsUnit.Pixel);
        _valueFont = new Font("Segoe UI Semibold", fontPx, FontStyle.Regular, GraphicsUnit.Pixel);

        bool vertical = string.Equals(settings.Layout, "vertical", StringComparison.OrdinalIgnoreCase);
        Size = vertical ? LayoutVertical(dpi) : LayoutHorizontal(dpi);
    }

    /// <summary>Verdadeiro se o widget exibe esse valor (usado para ligar só os leitores necessários).</summary>
    public bool Shows(MetricSource source)
    {
        foreach (MetricGroup group in _groups)
        {
            foreach (ValueCell cell in group.Cells)
            {
                if (cell.Source == source)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Aplica uma leitura. Retorna verdadeiro só se algo exibido mudou (regra 6).</summary>
    public bool Update(in SensorSnapshot snapshot)
    {
        bool changed = false;
        foreach (MetricGroup group in _groups)
        {
            foreach (ValueCell cell in group.Cells)
            {
                int value = ToDisplayValue(cell.Source, snapshot, out bool warn);
                changed |= cell.SetValue(value, warn);
            }
        }

        return changed;
    }

    /// <summary>Desenha rótulos e valores. O fundo é responsabilidade de quem chama.</summary>
    public void Paint(Graphics graphics, Point offset)
    {
        if (_labelFont is null || _valueFont is null)
        {
            return;
        }

        foreach (MetricGroup group in _groups)
        {
            Rectangle labelBounds = group.LabelBounds;
            labelBounds.Offset(offset);
            TextRenderer.DrawText(graphics, group.Label, _labelFont, labelBounds, _labelColor, LabelFlags);

            foreach (ValueCell cell in group.Cells)
            {
                Rectangle bounds = cell.Bounds;
                bounds.Offset(offset);
                TextRenderer.DrawText(
                    graphics,
                    cell.Text.AsSpan(0, cell.TextLength),
                    _valueFont,
                    bounds,
                    cell.Warn ? WarningColor : _valueColor,
                    ValueFlags);
            }
        }
    }

    public void Dispose()
    {
        _labelFont?.Dispose();
        _valueFont?.Dispose();
        _labelFont = null;
        _valueFont = null;
    }

    public static Color ParseColor(string? hex, Color fallback)
    {
        if (hex is { Length: 7 } && hex[0] == '#'
            && int.TryParse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        return fallback;
    }

    /// <summary>Monta os grupos (CPU, GPU, RAM) na ordem das métricas ligadas.</summary>
    private static MetricGroup[] BuildGroups(AppSettings settings)
    {
        var groups = new List<MetricGroup>(3);

        foreach (MetricSetting metric in settings.Metrics)
        {
            if (!metric.Enabled || ToSource(metric, settings.Compact) is not MetricSource source)
            {
                continue;
            }

            string label = GroupLabel(source);
            MetricGroup? group = groups.Find(g => g.Label == label);
            if (group is null)
            {
                group = new MetricGroup(label);
                groups.Add(group);
            }

            group.Add(new ValueCell(source));
        }

        if (groups.Count == 0)
        {
            // Nenhuma métrica ligada: mostra pelo menos a CPU, para o widget não sumir.
            var fallback = new MetricGroup("CPU");
            fallback.Add(new ValueCell(MetricSource.CpuUsage));
            groups.Add(fallback);
        }

        return groups.ToArray();
    }

    private static MetricSource? ToSource(MetricSetting metric, bool compact) => metric.Id switch
    {
        MetricIds.CpuUsage => MetricSource.CpuUsage,
        MetricIds.GpuUsage => MetricSource.GpuUsage,
        // Modo compacto: só porcentagens.
        MetricIds.CpuTemp => compact ? null : MetricSource.CpuTemp,
        MetricIds.GpuTemp => compact ? null : MetricSource.GpuTemp,
        MetricIds.RamUsage => string.Equals(metric.Unit, MetricSetting.UnitGigabytes, StringComparison.OrdinalIgnoreCase)
            ? MetricSource.RamGigabytes
            : MetricSource.RamPercent,
        _ => null,
    };

    private static string GroupLabel(MetricSource source) => source switch
    {
        MetricSource.CpuUsage or MetricSource.CpuTemp => "CPU",
        MetricSource.GpuUsage or MetricSource.GpuTemp => "GPU",
        _ => "RAM",
    };

    /// <summary>Converte a leitura no inteiro exibido (porcentagem, graus ou décimos de GB).</summary>
    private int ToDisplayValue(MetricSource source, in SensorSnapshot snapshot, out bool warn)
    {
        warn = false;
        switch (source)
        {
            case MetricSource.CpuUsage:
                return Round(snapshot.CpuPercent);
            case MetricSource.GpuUsage:
                return Round(snapshot.GpuPercent);
            case MetricSource.RamPercent:
                return Round(snapshot.RamPercent);
            case MetricSource.RamGigabytes:
                return Round(snapshot.RamUsedGb * 10f);
            case MetricSource.CpuTemp:
                warn = snapshot.CpuTempC >= _warnCelsius;
                return Round(ToUnit(snapshot.CpuTempC));
            case MetricSource.GpuTemp:
                warn = snapshot.GpuTempC >= _warnCelsius;
                return Round(ToUnit(snapshot.GpuTempC));
            default:
                return ValueCell.NoValue;
        }
    }

    private float? ToUnit(float? celsius) => _useFahrenheit ? (celsius * 9f / 5f) + 32f : celsius;

    private static int Round(float? value) =>
        value.HasValue ? (int)MathF.Round(value.Value) : ValueCell.NoValue;

    private static int Scale(int value, int dpi) => (int)(value * dpi / 96f);

    private int LineHeight()
    {
        Size proposed = new(int.MaxValue, int.MaxValue);
        int height = TextRenderer.MeasureText("CPU", _labelFont, proposed, LabelFlags).Height;
        return Math.Max(height, TextRenderer.MeasureText("100%", _valueFont, proposed, ValueFlags).Height);
    }

    private int MeasureWidth(string text, Font? font, TextFormatFlags flags) =>
        TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), flags).Width;

    /// <summary>Uma linha: <c>CPU 23% 54°   GPU 14% 48°   RAM 57%</c>. Larguras fixas pelo maior texto possível.</summary>
    private Size LayoutHorizontal(int dpi)
    {
        int padX = Scale(12, dpi);
        int padY = Scale(6, dpi);
        int labelGap = Scale(5, dpi);
        int cellGap = Scale(7, dpi);
        int groupGap = Scale(16, dpi);
        int height = LineHeight();

        int x = padX;
        for (int g = 0; g < _groups.Length; g++)
        {
            MetricGroup group = _groups[g];
            int labelWidth = MeasureWidth(group.Label, _labelFont, LabelFlags);
            group.LabelBounds = new Rectangle(x, padY, labelWidth, height);
            x += labelWidth + labelGap;
            x = LayoutCells(group, x, padY, height, cellGap);

            if (g < _groups.Length - 1)
            {
                x += groupGap;
            }
        }

        return new Size(x + padX, height + (padY * 2));
    }

    /// <summary>Um grupo por linha, com os rótulos alinhados numa coluna.</summary>
    private Size LayoutVertical(int dpi)
    {
        int padX = Scale(12, dpi);
        int padY = Scale(8, dpi);
        int labelGap = Scale(8, dpi);
        int cellGap = Scale(7, dpi);
        int rowGap = Scale(4, dpi);
        int height = LineHeight();

        int labelColumn = 0;
        foreach (MetricGroup group in _groups)
        {
            labelColumn = Math.Max(labelColumn, MeasureWidth(group.Label, _labelFont, LabelFlags));
        }

        int y = padY;
        int maxRight = 0;
        for (int g = 0; g < _groups.Length; g++)
        {
            MetricGroup group = _groups[g];
            group.LabelBounds = new Rectangle(padX, y, labelColumn, height);
            int right = LayoutCells(group, padX + labelColumn + labelGap, y, height, cellGap);
            maxRight = Math.Max(maxRight, right);
            y += height + (g < _groups.Length - 1 ? rowGap : 0);
        }

        return new Size(maxRight + padX, y + padY);
    }

    private int LayoutCells(MetricGroup group, int x, int y, int height, int cellGap)
    {
        for (int c = 0; c < group.Cells.Length; c++)
        {
            ValueCell cell = group.Cells[c];
            int width = MeasureWidth(cell.WidestText, _valueFont, ValueFlags);
            cell.Bounds = new Rectangle(x, y, width, height);
            x += width;

            if (c < group.Cells.Length - 1)
            {
                x += cellGap;
            }
        }

        return x;
    }

    /// <summary>Um grupo do widget: rótulo ("CPU") e seus valores (uso, temperatura).</summary>
    private sealed class MetricGroup
    {
        private ValueCell[] _cells = [];

        public MetricGroup(string label)
        {
            Label = label;
        }

        public string Label { get; }

        public ValueCell[] Cells => _cells;

        public Rectangle LabelBounds { get; set; }

        public void Add(ValueCell cell)
        {
            foreach (ValueCell existing in _cells)
            {
                if (existing.Source == cell.Source)
                {
                    return; // métrica repetida no JSON
                }
            }

            Array.Resize(ref _cells, _cells.Length + 1);
            _cells[^1] = cell;
        }
    }

    /// <summary>Um valor exibido: texto num buffer reaproveitado e sua posição.</summary>
    private sealed class ValueCell
    {
        public const int NoValue = int.MinValue;

        public ValueCell(MetricSource source)
        {
            Source = source;
            WidestText = source switch
            {
                MetricSource.CpuTemp or MetricSource.GpuTemp => "100°",
                MetricSource.RamGigabytes => "88.8 GB",
                _ => "100%",
            };
            TextLength = Format(Text, NoValue);
        }

        public MetricSource Source { get; }

        /// <summary>Maior texto possível, usado para fixar a largura.</summary>
        public string WidestText { get; }

        public char[] Text { get; } = new char[16];

        public int TextLength { get; private set; }

        public int Value { get; private set; } = NoValue;

        /// <summary>Acima do limite de alerta: desenhado em vermelho.</summary>
        public bool Warn { get; private set; }

        public Rectangle Bounds { get; set; }

        /// <summary>Atualiza o valor; retorna verdadeiro só se o que é exibido mudou.</summary>
        public bool SetValue(int value, bool warn)
        {
            if (value == Value && warn == Warn)
            {
                return false;
            }

            Value = value;
            Warn = warn;
            TextLength = Format(Text, value);
            return true;
        }

        // Formatação manual e invariável (InvariantGlobalization ligado), sem alocar strings.
        private int Format(Span<char> destination, int value)
        {
            if (value == NoValue)
            {
                Unavailable.AsSpan().CopyTo(destination);
                return Unavailable.Length;
            }

            int written;
            switch (Source)
            {
                case MetricSource.CpuTemp or MetricSource.GpuTemp:
                    value.TryFormat(destination, out written, default, CultureInfo.InvariantCulture);
                    destination[written++] = '°';
                    return written;

                case MetricSource.RamGigabytes:
                    // value está em décimos de GB: 123 → "12.3 GB".
                    (value / 10).TryFormat(destination, out written, default, CultureInfo.InvariantCulture);
                    destination[written++] = '.';
                    destination[written++] = (char)('0' + (value % 10));
                    " GB".AsSpan().CopyTo(destination.Slice(written));
                    return written + 3;

                default:
                    value.TryFormat(destination, out written, default, CultureInfo.InvariantCulture);
                    destination[written++] = '%';
                    return written;
            }
        }
    }
}
