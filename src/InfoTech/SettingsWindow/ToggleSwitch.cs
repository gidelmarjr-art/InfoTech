using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace InfoTech.SettingsWindow;

/// <summary>Interruptor no estilo do Windows 11 ("Ativado"/"Desativado" + chave arredondada).</summary>
internal sealed class ToggleSwitch : Control
{
    private bool _checked;

    public ToggleSwitch(bool initial = false)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable,
            true);
        _checked = initial;
        AutoSize = true;
        Size = GetPreferredSize(Size.Empty);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = true;
        Font = SettingsTheme.Body;
        AccessibleRole = AccessibleRole.CheckButton;
        UpdateAccessibleDescription();
    }

    public event EventHandler? CheckedChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            UpdateAccessibleDescription();
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Focus();
        Checked = !Checked;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            Checked = !Checked;
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int trackWidth = LogicalToDeviceUnits(40);
        int trackHeight = LogicalToDeviceUnits(20);
        var track = new Rectangle(Width - trackWidth - 1, (Height - trackHeight) / 2, trackWidth, trackHeight);

        // Texto à esquerda da chave, como nas Configurações do Windows.
        var textBounds = new Rectangle(0, 0, track.Left - LogicalToDeviceUnits(10), Height);
        TextRenderer.DrawText(
            g,
            _checked ? "Ativado" : "Desativado",
            Font,
            textBounds,
            Enabled ? SettingsTheme.Text : SettingsTheme.SubText,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath path = Ui.FluentMenuRenderer.RoundedRect(track, trackHeight / 2);

        if (_checked)
        {
            using var fill = new SolidBrush(Enabled ? SettingsTheme.Accent : SettingsTheme.ToggleOff);
            g.FillPath(fill, path);

            int knob = trackHeight - LogicalToDeviceUnits(8);
            var knobBounds = new Rectangle(track.Right - knob - LogicalToDeviceUnits(4), track.Top + (trackHeight - knob) / 2, knob, knob);
            using var knobOn = new SolidBrush(SettingsTheme.ToggleKnobOn);
            g.FillEllipse(knobOn, knobBounds);
        }
        else
        {
            using var border = new Pen(SettingsTheme.ToggleOff, LogicalToDeviceUnits(1));
            g.DrawPath(border, path);

            int knob = trackHeight - LogicalToDeviceUnits(10);
            var knobBounds = new Rectangle(track.Left + LogicalToDeviceUnits(5), track.Top + (trackHeight - knob) / 2, knob, knob);
            using var knobBrush = new SolidBrush(SettingsTheme.ToggleKnobOff);
            g.FillEllipse(knobBrush, knobBounds);
        }

        if (Focused && ShowFocusCues)
        {
            using var focusPen = new Pen(SettingsTheme.Text, 1f) { DashStyle = DashStyle.Dot };
            g.DrawPath(focusPen, path);
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size text = TextRenderer.MeasureText("Desativado", Font, Size.Empty,
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        int gap = LogicalToDeviceUnits(10);
        int trackWidth = LogicalToDeviceUnits(40);
        int width = text.Width + gap + trackWidth + LogicalToDeviceUnits(2);
        int height = Math.Max(LogicalToDeviceUnits(28), text.Height + LogicalToDeviceUnits(8));
        return new Size(width, height);
    }

    private void UpdateAccessibleDescription()
    {
        AccessibleDescription = _checked
            ? "Ativado. Pressione Espaço para desativar."
            : "Desativado. Pressione Espaço para ativar.";
    }
}
