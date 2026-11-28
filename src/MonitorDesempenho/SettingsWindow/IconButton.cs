using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>Botão pequeno só com ícone (setas de ordenar), com destaque ao passar o mouse.</summary>
internal sealed class IconButton : Control
{
    private readonly string _glyph;
    private bool _hover;

    public IconButton(string glyph, string tooltip)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable,
            true);
        _glyph = glyph;
        Size = new Size(32, 32);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        AccessibleName = tooltip;
        Margin = new Padding(0, 0, 4, 0);
    }

    protected override void OnMouseEnter(System.EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(System.EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override void OnEnabledChanged(System.EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_hover && Enabled)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using GraphicsPath path = Ui.FluentMenuRenderer.RoundedRect(
                new Rectangle(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(4));
            using var brush = new SolidBrush(SettingsTheme.NavHover);
            e.Graphics.FillPath(brush, path);
        }

        TextRenderer.DrawText(
            e.Graphics,
            _glyph,
            SettingsTheme.SmallIcon,
            ClientRectangle,
            Enabled ? SettingsTheme.Text : SettingsTheme.DisabledText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
