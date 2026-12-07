using QuickInk.Core.Models;

namespace QuickInk.Core.Geometry;

/// <summary>
/// Physical pixel bounds and DPI scale factors for a single display monitor.
/// </summary>
public readonly record struct MonitorBounds(
    string DeviceName,
    int LeftPx,
    int TopPx,
    int WidthPx,
    int HeightPx,
    double DpiScaleX,
    double DpiScaleY,
    bool IsPrimary)
{
    public double WidthDip => WidthPx / Math.Max(0.25, DpiScaleX);
    public double HeightDip => HeightPx / Math.Max(0.25, DpiScaleY);
}

/// <summary>
/// Converts between global virtual-screen physical pixels and per-monitor local WPF DIP coordinates.
/// </summary>
public static class CoordinateTransform
{
    public static StrokePoint PhysicalToMonitorDip(double virtualPxX, double virtualPxY, MonitorBounds monitor)
    {
        var scaleX = Math.Max(0.25, monitor.DpiScaleX);
        var scaleY = Math.Max(0.25, monitor.DpiScaleY);
        return new StrokePoint(
            (virtualPxX - monitor.LeftPx) / scaleX,
            (virtualPxY - monitor.TopPx) / scaleY);
    }

    public static StrokePoint MonitorDipToPhysical(double localDipX, double localDipY, MonitorBounds monitor, float pressure = 0.5f)
    {
        var scaleX = Math.Max(0.25, monitor.DpiScaleX);
        var scaleY = Math.Max(0.25, monitor.DpiScaleY);
        return new StrokePoint(
            monitor.LeftPx + localDipX * scaleX,
            monitor.TopPx + localDipY * scaleY,
            pressure);
    }
}
