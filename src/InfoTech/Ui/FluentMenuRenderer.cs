using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace InfoTech.Ui;

/// <summary>
/// Desenha o menu da bandeja no estilo escuro do Windows 11: fundo grafite, destaque arredondado ao passar
/// o mouse, ícone à esquerda e marca de seleção no lugar do ícone quando o item está marcado.
/// O ícone de cada item vem do <see cref="ToolStripItem.Tag"/> (um caractere de <see cref="FluentIcons"/>).
/// Fontes e pincéis são criados uma vez.
/// </summary>
internal sealed class FluentMenuRenderer : ToolStripRenderer
{
    public static readonly Color Background = Color.FromArgb(44, 44, 44);
    public static readonly Color Border = Color.FromArgb(64, 64, 64);

    private static readonly Color HoverColor = Color.FromArgb(61, 61, 61);
    private static readonly Color TextColor = Color.FromArgb(255, 255, 255);
    private static readonly Color DisabledTextColor = Color.FromArgb(120, 120, 120);
    private static readonly Color SeparatorColor = Color.FromArgb(64, 64, 64);

    private const TextFormatFlags IconFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;

    // A margem do ícone é desenhada pelo próprio renderer. Assim, ícones e textos partem sempre das
    // mesmas colunas, tanto no menu da bandeja quanto no menu aberto sobre o widget.
    private const int IconLeft = 10;
    private const int IconWidth = 20;

    private readonly Font _iconFont = FluentIcons.CreateFont(11f);
    private readonly SolidBrush _hoverBrush = new(HoverColor);
    private readonly Pen _separatorPen = new(SeparatorColor);

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        e.Graphics.Clear(Background);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        // A borda e os cantos arredondados vêm do DWM (veja TrayController).
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
        // Sem a faixa cinza padrão atrás dos ícones.
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled)
        {
            return;
        }

        var bounds = new Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2);
        int radius = e.Item.Height / 5;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath path = RoundedRect(bounds, radius);
        e.Graphics.FillPath(_hoverBrush, path);
        e.Graphics.SmoothingMode = SmoothingMode.None;
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        // A marca é desenhada junto com o texto, no lugar do ícone.
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        Color color = e.Item.Enabled ? TextColor : DisabledTextColor;
        e.TextColor = color;

        // Não delegamos para o renderer padrão: ele ignora a coluna reservada no Padding quando não há
        // ImageMargin e acabava desenhando o texto sobre o ícone em alguns pontos de abertura do menu.
        int textLeft = Scale(e.Graphics, 40);
        int textRight = Scale(e.Graphics, 12);
        var textBounds = new Rectangle(textLeft, 0, Math.Max(1, e.Item.Width - textLeft - textRight), e.Item.Height);
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, textBounds, color,
            TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
            | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        string? glyph = e.Item is ToolStripMenuItem { Checked: true } ? FluentIcons.CheckMark : e.Item.Tag as string;
        if (glyph is not null)
        {
            int iconLeft = Scale(e.Graphics, IconLeft);
            int iconWidth = Scale(e.Graphics, IconWidth);
            var iconBounds = new Rectangle(iconLeft, 0, iconWidth, e.Item.Height);
            TextRenderer.DrawText(e.Graphics, glyph, _iconFont, iconBounds, color, IconFlags);
        }

    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(_separatorPen, 0, y, e.Item.Width, y);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = TextColor;
        base.OnRenderArrow(e);
    }

    public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        if (d <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static int Scale(Graphics graphics, int value) => (int)Math.Round(value * graphics.DpiX / 96f);
}
