using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MonitorDesempenho.Rendering;
using MonitorDesempenho.Sensors;
using MonitorDesempenho.Ui;

namespace MonitorDesempenho.SettingsWindow;

/// <summary>
/// Prévia do widget (RF-12): usa o mesmo <see cref="WidgetRenderer"/> do widget real, sobre um fundo que
/// imita um papel de parede, e muda na hora conforme as opções. Os valores são de exemplo: os sensores
/// rodam só no processo do widget (D-07).
/// </summary>
internal sealed class WidgetPreview : Control
{
    // Valores de exemplo (os mesmos da seção 8 do PROJETO).
    private static readonly SensorSnapshot Sample = new(23f, 54f, 14f, 48f, 57f, 9.1f);

    private readonly SettingsSession _session;
    private readonly WidgetRenderer _renderer = new();

    public WidgetPreview(SettingsSession session)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        _session = session;
        Height = 200;
        Margin = new Padding(0, 0, 0, 4);
        BackColor = SettingsTheme.Window;
        _session.Changed += RefreshPreview;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RefreshPreview();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        RefreshPreview();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _session.Changed -= RefreshPreview;
            _renderer.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath backdrop = FluentMenuRenderer.RoundedRect(bounds, LogicalToDeviceUnits(8)))
        using (var gradient = new LinearGradientBrush(bounds, Color.FromArgb(0, 84, 166), Color.FromArgb(128, 92, 196), 20f))
        {
            g.FillPath(gradient, backdrop);
        }

        Size size = _renderer.Size;
        var widget = new Rectangle((Width - size.Width) / 2, (Height - size.Height) / 2, size.Width, size.Height);

        int alpha = (int)Math.Round(Math.Clamp(_session.Settings.Opacity, 0.2, 1.0) * 255);
        using (GraphicsPath widgetPath = FluentMenuRenderer.RoundedRect(widget, LogicalToDeviceUnits(8)))
        using (var fill = new SolidBrush(Color.FromArgb(alpha, _renderer.BackgroundColor)))
        {
            g.FillPath(fill, widgetPath);
        }

        g.SmoothingMode = SmoothingMode.None;
        _renderer.Paint(g, widget.Location);

        TextRenderer.DrawText(
            g,
            "Prévia com valores de exemplo",
            SettingsTheme.Caption,
            new Rectangle(LogicalToDeviceUnits(14), Height - LogicalToDeviceUnits(30), Width, LogicalToDeviceUnits(22)),
            Color.FromArgb(225, 255, 255, 255),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void RefreshPreview()
    {
        _renderer.Configure(_session.Settings, DeviceDpi);
        _renderer.Update(Sample);
        Invalidate();
    }
}
