using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RuntimeTest;

/// <summary>Esqueleto mínimo do widget, idêntico nos dois runtimes (só APIs disponíveis no .NET Framework 4.8).</summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SkeletonForm());
    }
}

internal sealed class SkeletonForm : Form
{
    private readonly Timer _timer = new() { Interval = 1000 };
    private readonly Font _font = new("Segoe UI Semibold", 10f);
    private ulong _lastIdle;
    private ulong _lastTotal;
    private string _text = "CPU —   RAM —";

    public SkeletonForm()
    {
        Text = "RuntimeTest (" + RuntimeInformation.FrameworkDescription + ")";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(40, 40);
        ClientSize = new Size(200, 28);
        BackColor = Color.FromArgb(28, 28, 28);
        DoubleBuffered = true;

        GetSystemTimes(out _lastIdle, out ulong kernel, out ulong user);
        _lastTotal = kernel + user;
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        TextRenderer.DrawText(e.Graphics, _text, _font, ClientRectangle, Color.White,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _font.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Tick()
    {
        GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
        ulong total = kernel + user;
        ulong dTotal = total - _lastTotal;
        ulong dIdle = idle - _lastIdle;
        _lastIdle = idle;
        _lastTotal = total;
        int cpu = dTotal == 0 ? 0 : (int)((dTotal - dIdle) * 100 / dTotal);

        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
        GlobalMemoryStatusEx(ref mem);
        int ram = (int)((mem.ullTotalPhys - mem.ullAvailPhys) * 100 / mem.ullTotalPhys);

        string text = "CPU " + cpu.ToString(CultureInfo.InvariantCulture) + "%   RAM " + ram.ToString(CultureInfo.InvariantCulture) + "%";
        if (text != _text)
        {
            _text = text;
            Invalidate();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);
}
