using System;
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
/// </summary>
internal sealed class OverlayForm : Form
{
    private const string Unavailable = "—";
    private const string WidestValue = "100%";
    private const float BaseFontPx = 13f;
    private const int EdgeMargin = 16;

    private static readonly Color BackgroundColor = Color.FromArgb(28, 28, 28);
    private static readonly Color LabelColor = Color.FromArgb(0x4C, 0xC2, 0xFF);
    private static readonly Color ValueColor = Color.FromArgb(240, 240, 240);

    private const TextFormatFlags LabelFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left;

    private const TextFormatFlags ValueFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Right;

    private readonly AppSettings _settings;
    private readonly SensorService _sensors;
    private readonly MetricSlot[] _slots;
    private readonly MetricSlot _cpuSlot;
    private readonly MetricSlot _ramSlot;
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

        // Fase 1: só CPU e RAM. A lista virá de settings.Metrics nas próximas fases.
        _cpuSlot = new MetricSlot("CPU");
        _ramSlot = new MetricSlot("RAM");
        _slots = [_cpuSlot, _ramSlot];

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
        for (int i = 0; i < _slots.Length; i++)
        {
            MetricSlot slot = _slots[i];
            TextRenderer.DrawText(e.Graphics, slot.Label, _labelFont, slot.LabelBounds, LabelColor, LabelFlags);
            TextRenderer.DrawText(
                e.Graphics, slot.Text.AsSpan(0, slot.TextLength), _valueFont, slot.ValueBounds, ValueColor, ValueFlags);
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

        bool changed = _cpuSlot.SetValue(ToDisplayValue(snapshot.CpuPercent));
        changed |= _ramSlot.SetValue(ToDisplayValue(snapshot.RamPercent));

        // Regra 6: só redesenha quando algo exibido mudou.
        if (changed)
        {
            Invalidate();
        }
    }

    private static int ToDisplayValue(float? percent) =>
        percent.HasValue ? (int)MathF.Round(percent.Value) : MetricSlot.NoValue;

    private void CreateFonts()
    {
        _labelFont?.Dispose();
        _valueFont?.Dispose();

        float scale = DeviceDpi / 96f * (float)_settings.FontScale;
        _labelFont = new Font("Segoe UI", BaseFontPx * scale, FontStyle.Regular, GraphicsUnit.Pixel);
        _valueFont = new Font("Segoe UI Semibold", BaseFontPx * scale, FontStyle.Regular, GraphicsUnit.Pixel);
    }

    /// <summary>
    /// Calcula posições e tamanho uma única vez (e ao mudar de DPI). A largura do valor é medida
    /// com "100%", então o widget não muda de tamanho a cada leitura.
    /// </summary>
    private void UpdateLayoutMetrics()
    {
        float scale = DeviceDpi / 96f;
        int padX = (int)(12 * scale);
        int padY = (int)(6 * scale);
        int labelGap = (int)(5 * scale);
        int itemGap = (int)(16 * scale);

        Size proposed = new(int.MaxValue, int.MaxValue);
        Size widest = TextRenderer.MeasureText(WidestValue, _valueFont, proposed, ValueFlags);
        int height = Math.Max(widest.Height, TextRenderer.MeasureText("CPU", _labelFont, proposed, LabelFlags).Height);

        int x = padX;
        for (int i = 0; i < _slots.Length; i++)
        {
            MetricSlot slot = _slots[i];
            int labelWidth = TextRenderer.MeasureText(slot.Label, _labelFont, proposed, LabelFlags).Width;

            slot.LabelBounds = new Rectangle(x, padY, labelWidth, height);
            x += labelWidth + labelGap;
            slot.ValueBounds = new Rectangle(x, padY, widest.Width, height);
            x += widest.Width;

            if (i < _slots.Length - 1)
            {
                x += itemGap;
            }
        }

        ClientSize = new Size(x + padX, height + (padY * 2));
    }

    private Point ResolveStartLocation()
    {
        // RF-04: só usa a posição salva se ela ainda estiver em algum monitor conectado.
        if (_settings.WindowX is int savedX && _settings.WindowY is int savedY)
        {
            var saved = new Rectangle(savedX, savedY, Width, Height);
            foreach (Screen screen in Screen.AllScreens)
            {
                if (screen.WorkingArea.IntersectsWith(saved))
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

    /// <summary>Uma métrica exibida: rótulo fixo, texto do valor num buffer reaproveitado e posições.</summary>
    private sealed class MetricSlot
    {
        public const int NoValue = int.MinValue;

        public MetricSlot(string label)
        {
            Label = label;
            TextLength = Format(Text, NoValue);
        }

        public string Label { get; }

        public char[] Text { get; } = new char[8];

        public int TextLength { get; private set; }

        public int Value { get; private set; } = NoValue;

        public Rectangle LabelBounds { get; set; }

        public Rectangle ValueBounds { get; set; }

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
        private static int Format(Span<char> destination, int value)
        {
            if (value == NoValue)
            {
                Unavailable.AsSpan().CopyTo(destination);
                return Unavailable.Length;
            }

            value.TryFormat(destination, out int written, default, CultureInfo.InvariantCulture);
            destination[written++] = '%';
            return written;
        }
    }
}
