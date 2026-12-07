using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>Círculo de cor para escolher a cor de destaque; mostra um anel quando selecionado.</summary>
internal sealed class ColorSwatch : Control
{
    private bool _selected;
    private readonly bool _isCustom;

    public ColorSwatch(Color color, string name, bool isCustom = false)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable,
            true);
        SwatchColor = color;
        _isCustom = isCustom;
        AccessibleName = name;
        AccessibleRole = AccessibleRole.RadioButton;
        UpdateAccessibleDescription();
        // Área de toque um pouco maior, mantendo os seletores compactos na mesma linha.
        Size = new Size(32, 32);
        Margin = new Padding(0, 0, 2, 0);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public Color SwatchColor { get; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            UpdateAccessibleDescription();
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int inset = LogicalToDeviceUnits(5);
        using (var brush = new SolidBrush(_isCustom ? SettingsTheme.CardHover : SwatchColor))
        {
            g.FillEllipse(brush, inset, inset, Width - (inset * 2) - 1, Height - (inset * 2) - 1);
        }

        // Contorno discreto para cores claras (como o branco) não sumirem no cartão.
        using (var outline = new Pen(SettingsTheme.SwatchOutline))
        {
            g.DrawEllipse(outline, inset, inset, Width - (inset * 2) - 1, Height - (inset * 2) - 1);
        }

        if (_selected)
        {
            using var ring = new Pen(SettingsTheme.Text, LogicalToDeviceUnits(2));
            int r = LogicalToDeviceUnits(1);
            g.DrawEllipse(ring, r, r, Width - (r * 2) - 1, Height - (r * 2) - 1);

        }

        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(SettingsTheme.Text, LogicalToDeviceUnits(1)) { DashStyle = DashStyle.Dot };
            int focusInset = LogicalToDeviceUnits(1);
            g.DrawEllipse(focus, focusInset, focusInset, Width - (focusInset * 2) - 1, Height - (focusInset * 2) - 1);
        }

        if (_isCustom)
        {
            // Duas linhas desenhadas a partir do centro geométrico evitam o desalinhamento óptico
            // que a fonte de ícones introduzia no símbolo de adição.
            int centerX = Width / 2;
            int centerY = Height / 2;
            int arm = LogicalToDeviceUnits(4);
            using var plus = new Pen(SettingsTheme.Text, LogicalToDeviceUnits(2))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            g.DrawLine(plus, centerX - arm, centerY, centerX + arm, centerY);
            g.DrawLine(plus, centerX, centerY - arm, centerX, centerY + arm);
        }
        else if (_selected)
        {
            Color checkColor = SwatchColor.GetBrightness() > 0.65f ? Color.Black : Color.White;
            TextRenderer.DrawText(
                g,
                FluentIcons.CheckMark,
                SettingsTheme.SmallIcon,
                new Rectangle(0, 0, Width, Height),
                checkColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnClick(EventArgs e)
    {
        Focus();
        base.OnClick(e);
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

    private void UpdateAccessibleDescription()
    {
        string name = AccessibleName ?? "cor de destaque";
        AccessibleDescription = _selected
            ? $"Cor de destaque {name}, selecionada"
            : $"Escolher cor de destaque {name}";
    }
}
