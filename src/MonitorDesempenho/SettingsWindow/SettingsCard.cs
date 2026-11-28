using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MonitorDesempenho.Ui;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>
/// Cartão no estilo das Configurações do Windows 11: ícone, título, descrição e um controle à direita
/// (interruptor, lista, botões). Sem controle, pode ser clicável (mostra uma seta e navega).
/// </summary>
internal sealed class SettingsCard : Panel
{
    private readonly string _glyph;
    private readonly string _title;
    private readonly Control? _action;
    private readonly bool _clickable;
    private string? _description;
    private Color _descriptionColor = SettingsTheme.SubText;
    private bool _hover;

    public SettingsCard(string glyph, string title, string? description, Control? action = null, Action? onClick = null)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);

        _glyph = glyph;
        _title = title;
        _description = description;
        _action = action;
        _clickable = onClick is not null;

        BackColor = SettingsTheme.Window;
        Height = description is null ? 60 : 72;
        Margin = new Padding(0, 0, 0, 4);
        Font = SettingsTheme.Body;

        if (action is not null)
        {
            action.BackColor = SettingsTheme.Card;
            Controls.Add(action);
        }

        if (onClick is not null)
        {
            Cursor = Cursors.Hand;
            Click += (_, _) => onClick();
        }
    }

    /// <summary>Texto secundário; pode mudar depois (ex.: estado de um recurso).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Description
    {
        get => _description;
        set
        {
            _description = value;
            Invalidate();
        }
    }

    /// <summary>Destaca a descrição como aviso (cor âmbar).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool DescriptionIsWarning
    {
        get => _descriptionColor == SettingsTheme.Warning;
        set
        {
            _descriptionColor = value ? SettingsTheme.Warning : SettingsTheme.SubText;
            Invalidate();
        }
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);

        if (_action is not null)
        {
            int right = LogicalToDeviceUnits(16);
            _action.Location = new Point(
                Width - right - _action.Width,
                Math.Max(0, (Height - _action.Height) / 2));
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (_clickable)
        {
            _hover = true;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_clickable)
        {
            _hover = false;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = FluentMenuRenderer.RoundedRect(bounds, LogicalToDeviceUnits(5)))
        {
            using var fill = new SolidBrush(_hover ? SettingsTheme.CardHover : SettingsTheme.Card);
            using var border = new Pen(SettingsTheme.CardBorder);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        int iconLeft = LogicalToDeviceUnits(18);
        int iconWidth = LogicalToDeviceUnits(22);
        TextRenderer.DrawText(
            g,
            _glyph,
            SettingsTheme.Icon,
            new Rectangle(iconLeft, 0, iconWidth, Height),
            SettingsTheme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        int textLeft = iconLeft + iconWidth + LogicalToDeviceUnits(18);
        int textRight = _action is not null
            ? _action.Left - LogicalToDeviceUnits(16)
            : Width - LogicalToDeviceUnits(_clickable ? 48 : 16);
        int textWidth = Math.Max(10, textRight - textLeft);

        const TextFormatFlags lineFlags =
            TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;

        int titleHeight = TextRenderer.MeasureText(_title, Font).Height;
        if (string.IsNullOrEmpty(_description))
        {
            TextRenderer.DrawText(g, _title, Font, new Rectangle(textLeft, 0, textWidth, Height), SettingsTheme.Text,
                lineFlags | TextFormatFlags.VerticalCenter);
        }
        else
        {
            int descHeight = TextRenderer.MeasureText(_description, SettingsTheme.Caption).Height;
            int top = (Height - titleHeight - descHeight - LogicalToDeviceUnits(2)) / 2;
            TextRenderer.DrawText(g, _title, Font, new Rectangle(textLeft, top, textWidth, titleHeight), SettingsTheme.Text, lineFlags);
            TextRenderer.DrawText(
                g,
                _description,
                SettingsTheme.Caption,
                new Rectangle(textLeft, top + titleHeight + LogicalToDeviceUnits(2), textWidth, descHeight),
                _descriptionColor,
                lineFlags);
        }

        if (_clickable)
        {
            TextRenderer.DrawText(
                g,
                FluentIcons.ChevronRight,
                SettingsTheme.SmallIcon,
                new Rectangle(Width - LogicalToDeviceUnits(44), 0, LogicalToDeviceUnits(24), Height),
                SettingsTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
