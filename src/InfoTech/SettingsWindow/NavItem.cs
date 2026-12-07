using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace InfoTech.SettingsWindow;

/// <summary>Item do menu lateral: ícone + texto, destaque arredondado e barrinha de cor quando selecionado.</summary>
internal sealed class NavItem : Control
{
    private readonly string _glyph;
    private bool _hover;
    private bool _selected;

    /// <summary>Pedido de navegar para o item anterior (-1) ou posterior (+1) pelo teclado.</summary>
    public event EventHandler<NavigationRequestedEventArgs>? NavigationRequested;

    public NavItem(string glyph, string text)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);
        _glyph = glyph;
        Text = text;
        Size = new Size(260, 40);
        Margin = new Padding(0, 0, 0, 3);
        BackColor = SettingsTheme.Window;
        Font = SettingsTheme.Body;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PageTab;
        AccessibleName = text;
        UpdateAccessibleDescription();
    }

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

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            OnClick(e);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        else if (e.KeyCode is Keys.Up or Keys.Left)
        {
            NavigationRequested?.Invoke(this, new NavigationRequestedEventArgs(-1));
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.Down or Keys.Right)
        {
            NavigationRequested?.Invoke(this, new NavigationRequestedEventArgs(+1));
            e.Handled = true;
        }
    }

    protected override void OnClick(System.EventArgs e)
    {
        Focus();
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_selected || _hover)
        {
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using GraphicsPath path = Ui.FluentMenuRenderer.RoundedRect(bounds, LogicalToDeviceUnits(5));
            using var brush = new SolidBrush(_selected ? SettingsTheme.NavSelected : SettingsTheme.NavHover);
            g.FillPath(brush, path);
        }

        if (_selected)
        {
            // Barrinha de destaque à esquerda, como no Windows 11.
            int barHeight = LogicalToDeviceUnits(16);
            var bar = new Rectangle(0, (Height - barHeight) / 2, LogicalToDeviceUnits(3), barHeight);
            using GraphicsPath barPath = Ui.FluentMenuRenderer.RoundedRect(bar, LogicalToDeviceUnits(1));
            using var accent = new SolidBrush(SettingsTheme.Accent);
            g.FillPath(accent, barPath);
        }

        int iconLeft = LogicalToDeviceUnits(14);
        int iconWidth = LogicalToDeviceUnits(20);
        TextRenderer.DrawText(
            g,
            _glyph,
            SettingsTheme.Icon,
            new Rectangle(iconLeft, 0, iconWidth, Height),
            SettingsTheme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        int textLeft = iconLeft + iconWidth + LogicalToDeviceUnits(14);
        TextRenderer.DrawText(
            g,
            Text,
            Font,
            new Rectangle(textLeft, 0, Width - textLeft, Height),
            SettingsTheme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(g, ClientRectangle, SettingsTheme.Text, SettingsTheme.Window);
        }
    }

    protected override void OnGotFocus(System.EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(System.EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    private void UpdateAccessibleDescription()
    {
        AccessibleDescription = _selected
            ? $"Seção {Text} selecionada"
            : $"Abrir seção {Text}";
    }
}

internal sealed class NavigationRequestedEventArgs : EventArgs
{
    public NavigationRequestedEventArgs(int direction) => Direction = direction;

    public int Direction { get; }
}
