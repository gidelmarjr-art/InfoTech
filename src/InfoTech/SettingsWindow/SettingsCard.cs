using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using InfoTech.Ui;

namespace InfoTech.SettingsWindow;

/// <summary>
/// Cartão no estilo das Configurações do Windows 11: ícone, título, descrição e um controle à direita
/// (interruptor, lista, botões). Sem controle, pode ser clicável (mostra uma seta e navega).
/// </summary>
internal sealed class SettingsCard : Panel
{
    private readonly string _glyph;
    private string _title;
    private readonly Control? _action;
    private readonly bool _clickable;
    private string? _description;
    private Color _descriptionColor = SettingsTheme.SubText;
    private bool _hover;
    private bool _updatingLayout;

    public SettingsCard(string glyph, string title, string? description, Control? action = null, Action? onClick = null)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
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
        TabStop = _clickable;
        AccessibleRole = _clickable ? AccessibleRole.PushButton : AccessibleRole.Grouping;
        UpdateAccessibleText();

        if (action is not null)
        {
            action.BackColor = SettingsTheme.Card;
            ApplyActionAccessibility(action, title, description);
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
            UpdateAccessibleText();
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>Título principal; pode mudar depois (ex.: resultado de uma consulta).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            UpdateAccessibleText();
            PerformLayout();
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
            UpdateAccessibleText();
            Invalidate();
        }
    }

    /// <summary>Destaca a descrição com a cor de destaque do tema.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool DescriptionIsAccent
    {
        get => _descriptionColor == SettingsTheme.Accent;
        set
        {
            _descriptionColor = value ? SettingsTheme.Accent : SettingsTheme.SubText;
            UpdateAccessibleText();
            Invalidate();
        }
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);

        UpdateHeight();

        if (_action?.Visible == true)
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

    protected override void OnClick(EventArgs e)
    {
        if (_clickable)
        {
            Focus();
        }

        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_clickable && e.KeyCode is Keys.Enter or Keys.Space)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
            e.SuppressKeyPress = true;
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

        TextLayout layout = GetTextLayout();
        if (string.IsNullOrEmpty(_description))
        {
            TextRenderer.DrawText(g, _title, Font, new Rectangle(layout.Left, 0, layout.Width, Height), SettingsTheme.Text,
                SingleLineFlags | TextFormatFlags.VerticalCenter);
        }
        else
        {
            int top = (Height - layout.TitleHeight - layout.DescriptionHeight - LogicalToDeviceUnits(2)) / 2;
            TextRenderer.DrawText(g, _title, Font, new Rectangle(layout.Left, top, layout.Width, layout.TitleHeight), SettingsTheme.Text, MultiLineFlags);
            TextRenderer.DrawText(
                g,
                _description,
                SettingsTheme.Caption,
                new Rectangle(layout.Left, top + layout.TitleHeight + LogicalToDeviceUnits(2), layout.Width, layout.DescriptionHeight),
                _descriptionColor,
                MultiLineFlags);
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

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -LogicalToDeviceUnits(3), -LogicalToDeviceUnits(3)), SettingsTheme.Text, SettingsTheme.Card);
        }
    }

    private static readonly TextFormatFlags SingleLineFlags =
        TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

    private static readonly TextFormatFlags MultiLineFlags =
        TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;

    private void UpdateHeight()
    {
        if (_updatingLayout || Width <= 0)
        {
            return;
        }

        TextLayout layout = GetTextLayout();
        int verticalPadding = LogicalToDeviceUnits(24);
        int contentHeight = string.IsNullOrEmpty(_description)
            ? layout.TitleHeight
            : layout.TitleHeight + layout.DescriptionHeight + LogicalToDeviceUnits(2);
        int actionHeight = _action?.Visible == true ? _action.Height : 0;
        int desiredHeight = Math.Max(LogicalToDeviceUnits(_description is null ? 60 : 72), Math.Max(contentHeight, actionHeight) + verticalPadding);

        if (Height != desiredHeight)
        {
            _updatingLayout = true;
            Height = desiredHeight;
            _updatingLayout = false;
        }
    }

    private TextLayout GetTextLayout()
    {
        int iconLeft = LogicalToDeviceUnits(18);
        int iconWidth = LogicalToDeviceUnits(22);
        int left = iconLeft + iconWidth + LogicalToDeviceUnits(18);
        int right = _action?.Visible == true
            ? Width - LogicalToDeviceUnits(32) - _action.Width
            : Width - LogicalToDeviceUnits(_clickable ? 48 : 16);
        int width = Math.Max(LogicalToDeviceUnits(80), right - left);

        int titleHeight = TextRenderer.MeasureText(_title, Font, new Size(width, int.MaxValue), MultiLineFlags).Height;
        int descriptionHeight = string.IsNullOrEmpty(_description)
            ? 0
            : TextRenderer.MeasureText(_description, SettingsTheme.Caption, new Size(width, int.MaxValue), MultiLineFlags).Height;
        return new TextLayout(left, width, titleHeight, descriptionHeight);
    }

    private readonly record struct TextLayout(int Left, int Width, int TitleHeight, int DescriptionHeight);

    private void UpdateAccessibleText()
    {
        AccessibleName = _title;
        string detail = string.IsNullOrWhiteSpace(_description) ? _title : _description;
        if (_descriptionColor == SettingsTheme.Warning)
        {
            detail = "Atenção: " + detail;
        }

        AccessibleDescription = _clickable ? $"{detail}. Pressione Enter para abrir." : detail;
    }

    private static void ApplyActionAccessibility(Control action, string title, string? description)
    {
        string detail = string.IsNullOrWhiteSpace(description) ? title : description;
        if (string.IsNullOrWhiteSpace(action.AccessibleName))
        {
            action.AccessibleName = title;
        }

        if (string.IsNullOrWhiteSpace(action.AccessibleDescription))
        {
            action.AccessibleDescription = detail;
        }

        foreach (Control child in action.Controls)
        {
            ApplyActionAccessibility(child, title, description);
        }
    }
}
