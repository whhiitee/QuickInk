using System.Runtime.InteropServices;
using QuickInk.Core.Geometry;

namespace QuickInk.App.Interop;

/// <summary>
/// Enumerates physical display monitors with exact physical pixel bounds and effective per-monitor DPI scales.
/// </summary>
public static class MonitorService
{
    private const uint MONITORINFOF_PRIMARY = 1;

    public static IReadOnlyList<MonitorBounds> GetMonitors()
    {
        var list = new List<MonitorBounds>();

        NativeMethods.EnumDisplayMonitors(nint.Zero, nint.Zero,
            (nint hMonitor, nint _, ref NativeMethods.RECT _, nint _) =>
            {
                var info = new NativeMethods.MONITORINFOEX
                {
                    cbSize = (uint)Marshal.SizeOf<NativeMethods.MONITORINFOEX>()
                };

                if (!NativeMethods.GetMonitorInfo(hMonitor, ref info))
                    return true;

                uint dpiX = 96;
                uint dpiY = 96;
                try
                {
                    if (NativeMethods.GetDpiForMonitor(hMonitor, NativeMethods.MDT_EFFECTIVE_DPI, out var x, out var y) == 0)
                    {
                        dpiX = x;
                        dpiY = y;
                    }
                }
                catch
                {
                    // Fallback to 96 DPI on older environments
                }

                var width = info.rcMonitor.Right - info.rcMonitor.Left;
                var height = info.rcMonitor.Bottom - info.rcMonitor.Top;
                if (width > 0 && height > 0)
                {
                    list.Add(new MonitorBounds(
                        info.szDevice,
                        info.rcMonitor.Left,
                        info.rcMonitor.Top,
                        width,
                        height,
                        dpiX / 96.0,
                        dpiY / 96.0,
                        (info.dwFlags & MONITORINFOF_PRIMARY) != 0));
                }

                return true;
            },
            nint.Zero);

        if (list.Count == 0)
        {
            var primary = System.Windows.Forms.Screen.PrimaryScreen;
            if (primary is not null)
            {
                list.Add(new MonitorBounds(
                    primary.DeviceName,
                    primary.Bounds.Left,
                    primary.Bounds.Top,
                    primary.Bounds.Width,
                    primary.Bounds.Height,
                    1.0,
                    1.0,
                    true));
            }
        }

        return list;
    }

    public static (int Left, int Top, int Width, int Height) GetVirtualScreenPhysicalBounds(IReadOnlyList<MonitorBounds> monitors)
    {
        if (monitors.Count == 0)
            return (0, 0, 1920, 1080);

        var minX = monitors.Min(m => m.LeftPx);
        var minY = monitors.Min(m => m.TopPx);
        var maxX = monitors.Max(m => m.LeftPx + m.WidthPx);
        var maxY = monitors.Max(m => m.TopPx + m.HeightPx);
        return (minX, minY, maxX - minX, maxY - minY);
    }
}
