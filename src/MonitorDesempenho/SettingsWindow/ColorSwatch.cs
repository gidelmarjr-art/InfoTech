using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>Círculo de cor para escolher a cor de destaque; mostra um anel quando selecionado.</summary>
internal sealed class ColorSwatch : Control
{
    private bool _selected;

    public ColorSwatch(Color color, string name)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.SupportsTransparentBackColor,
            true);
        SwatchColor = color;
        AccessibleName = name;
        Size = new Size(30, 30);
        Margin = new Padding(0, 0, 6, 0);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
    }

    public Color SwatchColor { get; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int inset = LogicalToDeviceUnits(5);
        using (var brush = new SolidBrush(SwatchColor))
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
    }
}
