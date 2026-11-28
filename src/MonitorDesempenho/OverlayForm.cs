using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using MonitorDesempenho.Native;
using MonitorDesempenho.Sensors;
using MonitorDesempenho.Settings;

namespace MonitorDesempenho;

/// <summary>
/// Widget flutuante: sem borda, sempre no topo, arrastável. Desenha direto no formulário (GDI)
/// e só redesenha quando algum valor exibido mudou (decisão D-10).
/// Formato: <c>CPU 23% 54°   GPU 14% 48°   RAM 57%</c>, na ordem de <c>settings.Metrics</c>.
/// </summary>
internal sealed class OverlayForm : Form
{
    private const string Unavailable = "—";
    private const float BaseFontPx = 13f;
    private const int EdgeMargin = 16;

    private static readonly Color BackgroundColor = Color.FromArgb(28, 28, 28);
    private static readonly Color DefaultLabelColor = Color.FromArgb(0x4C, 0xC2, 0xFF);
    private static readonly Color ValueColor = Color.FromArgb(240, 240, 240);

    private const TextFormatFlags LabelFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left;

    private const TextFormatFlags ValueFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Right;

    private readonly AppSettings _settings;
    private readonly SensorService _sensors;
    private readonly MetricGroup[] _groups;
    private readonly bool _useFahrenheit;
    private readonly Color _labelColor;
    private readonly object _snapshotLock = new();
    private readonly Action _applyLatestSnapshot;

    private SensorSnapshot _latestSnapshot;
    private Font _labelFont = null!;
    private Font _valueFont = null!;

    public OverlayForm(AppSettings settings, SensorService sensors)
    {
        _settings = settings;
        _sensors = sensors;
        _applyLatestSnapshot = ApplyLatestSnapshot;
        _useFahrenheit = string.Equals(settings.TemperatureUnit, "F", StringComparison.OrdinalIgnoreCase);
        _labelColor = ParseColor(settings.AccentColor, DefaultLabelColor);
        _groups = BuildGroups(settings);

        Text = "Monitor de Desempenho";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.None; // a escala por DPI é feita manualmente em UpdateLayoutMetrics
        BackColor = BackgroundColor;
        DoubleBuffered = true;

        CreateFonts();
        UpdateLayoutMetrics();
        Location = ResolveStartLocation();

        // Só liga os leitores caros (GPU, LibreHardwareMonitor) se o widget for exibir esses valores.
        // Temperatura da CPU só com administrador: sem ele a leitura é impossível e a parte de CPU da
        // LibreHardwareMonitor custaria ~20 MB à toa (medido em 28/11/2026). O valor aparece como "—".
        _sensors.Configure(
            gpuUsage: Shows(MetricSource.GpuUsage),
            cpuTemperature: Shows(MetricSource.CpuTemp) && Program.IsElevated,
            gpuTemperature: Shows(MetricSource.GpuTemp));
        _sensors.SnapshotReady += OnSnapshotReady;
    }

    /// <summary>Modo travado: o mouse atravessa o widget (RF-05).</summary>
    /// <remarks>Estado vem do settings.json, não do designer: por isso não é serializado (WFO1000).</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Locked
    {
        get => _settings.Locked;
        set
        {
            if (_settings.Locked == value)
            {
                return;
            }

            _settings.Locked = value;
            ApplyClickThrough();
            SettingsStore.Save(_settings);
        }
    }

    /// <summary>Não rouba o foco do app que o usuário está usando.</summary>
    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // Fora do Alt+Tab e sem ativar ao clicar.
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        int corner = NativeMethods.DWMWCP_ROUND;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

        ApplyClickThrough();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);

        // Regra 8: oculto, não lê sensores.
        if (Visible)
        {
            _sensors.Start();
        }
        else
        {
            _sensors.Stop();
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        CreateFonts();
        UpdateLayoutMetrics();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButtons.Left && !_settings.Locked)
        {
            // Entrega o arraste ao Windows como se fosse a barra de título. Retorna ao soltar o mouse.
            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, NativeMethods.HTCAPTION, 0);
            SavePosition();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Nada é alocado aqui: fontes, cores e textos são reaproveitados.
        foreach (MetricGroup group in _groups)
        {
            TextRenderer.DrawText(e.Graphics, group.Label, _labelFont, group.LabelBounds, _labelColor, LabelFlags);

            foreach (ValueCell cell in group.Cells)
            {
                TextRenderer.DrawText(
                    e.Graphics, cell.Text.AsSpan(0, cell.TextLength), _valueFont, cell.Bounds, ValueColor, ValueFlags);
            }
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _sensors.SnapshotReady -= OnSnapshotReady;
        _sensors.Stop();
        SavePosition();
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _labelFont?.Dispose();
            _valueFont?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Monta os grupos (CPU, GPU, RAM) na ordem das métricas ligadas. Só na abertura.</summary>
    private static MetricGroup[] BuildGroups(AppSettings settings)
    {
        var groups = new List<MetricGroup>(3);

        foreach (MetricSetting metric in settings.Metrics)
        {
            if (metric is null || !metric.Enabled || ToSource(metric, settings.Compact) is not MetricSource source)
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

    private static Color ParseColor(string? hex, Color fallback)
    {
        if (hex is { Length: 7 } && hex[0] == '#'
            && int.TryParse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        return fallback;
    }

    private bool Shows(MetricSource source)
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

    /// <summary>Chamado na thread de fundo do <see cref="SensorService"/>.</summary>
    private void OnSnapshotReady(SensorSnapshot snapshot)
    {
        lock (_snapshotLock)
        {
            _latestSnapshot = snapshot;
        }

        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        try
        {
            // Regra 2: os controles só são tocados na thread da UI.
            BeginInvoke(_applyLatestSnapshot);
        }
        catch (InvalidOperationException)
        {
            // A janela fechou entre a verificação e a chamada.
        }
    }

    private void ApplyLatestSnapshot()
    {
        SensorSnapshot snapshot;
        lock (_snapshotLock)
        {
            snapshot = _latestSnapshot;
        }

        bool changed = false;
        foreach (MetricGroup group in _groups)
        {
            foreach (ValueCell cell in group.Cells)
            {
                changed |= cell.SetValue(ToDisplayValue(cell.Source, snapshot));
            }
        }

        // Regra 6: só redesenha quando algo exibido mudou.
        if (changed)
        {
            Invalidate();
        }
    }

    /// <summary>Converte a leitura no inteiro exibido (porcentagem, graus ou décimos de GB).</summary>
    private int ToDisplayValue(MetricSource source, in SensorSnapshot snapshot) => source switch
    {
        MetricSource.CpuUsage => Round(snapshot.CpuPercent),
        MetricSource.GpuUsage => Round(snapshot.GpuPercent),
        MetricSource.RamPercent => Round(snapshot.RamPercent),
        MetricSource.RamGigabytes => Round(snapshot.RamUsedGb * 10f),
        MetricSource.CpuTemp => Round(ToUnit(snapshot.CpuTempC)),
        MetricSource.GpuTemp => Round(ToUnit(snapshot.GpuTempC)),
        _ => ValueCell.NoValue,
    };

    private float? ToUnit(float? celsius) => _useFahrenheit ? (celsius * 9f / 5f) + 32f : celsius;

    private static int Round(float? value) =>
        value.HasValue ? (int)MathF.Round(value.Value) : ValueCell.NoValue;

    private void CreateFonts()
    {
        _labelFont?.Dispose();
        _valueFont?.Dispose();

        float scale = DeviceDpi / 96f * (float)_settings.FontScale;
        _labelFont = new Font("Segoe UI", BaseFontPx * scale, FontStyle.Regular, GraphicsUnit.Pixel);
        _valueFont = new Font("Segoe UI Semibold", BaseFontPx * scale, FontStyle.Regular, GraphicsUnit.Pixel);
    }

    /// <summary>
    /// Calcula posições e tamanho uma única vez (e ao mudar de DPI). Cada valor ocupa a largura do seu
    /// maior texto possível ("100%", "100°"...), então o widget não muda de tamanho a cada leitura.
    /// </summary>
    private void UpdateLayoutMetrics()
    {
        float scale = DeviceDpi / 96f;
        int padX = (int)(12 * scale);
        int padY = (int)(6 * scale);
        int labelGap = (int)(5 * scale);
        int cellGap = (int)(7 * scale);
        int groupGap = (int)(16 * scale);

        Size proposed = new(int.MaxValue, int.MaxValue);
        int height = TextRenderer.MeasureText("CPU", _labelFont, proposed, LabelFlags).Height;
        height = Math.Max(height, TextRenderer.MeasureText("100%", _valueFont, proposed, ValueFlags).Height);

        int x = padX;
        for (int g = 0; g < _groups.Length; g++)
        {
            MetricGroup group = _groups[g];
            int labelWidth = TextRenderer.MeasureText(group.Label, _labelFont, proposed, LabelFlags).Width;
            group.LabelBounds = new Rectangle(x, padY, labelWidth, height);
            x += labelWidth + labelGap;

            for (int c = 0; c < group.Cells.Length; c++)
            {
                ValueCell cell = group.Cells[c];
                int width = TextRenderer.MeasureText(cell.WidestText, _valueFont, proposed, ValueFlags).Width;
                cell.Bounds = new Rectangle(x, padY, width, height);
                x += width;

                if (c < group.Cells.Length - 1)
                {
                    x += cellGap;
                }
            }

            if (g < _groups.Length - 1)
            {
                x += groupGap;
            }
        }

        ClientSize = new Size(x + padX, height + (padY * 2));
    }

    private Point ResolveStartLocation()
    {
        // RF-04: só usa a posição salva se ela ainda estiver em algum monitor conectado.
        // Usa a área total (Bounds), não a WorkingArea: o widget pode ficar sobre a barra de tarefas.
        if (_settings.WindowX is int savedX && _settings.WindowY is int savedY)
        {
            var saved = new Rectangle(savedX, savedY, Width, Height);
            foreach (Screen screen in Screen.AllScreens)
            {
                if (screen.Bounds.IntersectsWith(saved))
                {
                    return saved.Location;
                }
            }
        }

        Rectangle area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        return new Point(area.Right - Width - EdgeMargin, area.Top + EdgeMargin);
    }

    private void SavePosition()
    {
        if (_settings.WindowX == Left && _settings.WindowY == Top)
        {
            return;
        }

        _settings.WindowX = Left;
        _settings.WindowY = Top;
        SettingsStore.Save(_settings);
    }

    private void ApplyClickThrough()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        nint exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE);
        const nint clickThrough = NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED;

        if (_settings.Locked)
        {
            NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, exStyle | clickThrough);
            // Uma janela "layered" sem atributos fica invisível: define opacidade total.
            NativeMethods.SetLayeredWindowAttributes(Handle, 0, 255, NativeMethods.LWA_ALPHA);
        }
        else
        {
            NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, exStyle & ~clickThrough);
        }

        Invalidate();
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

        public Rectangle Bounds { get; set; }

        /// <summary>Atualiza o valor; retorna verdadeiro só se o texto exibido mudou.</summary>
        public bool SetValue(int value)
        {
            if (value == Value)
            {
                return false;
            }

            Value = value;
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
