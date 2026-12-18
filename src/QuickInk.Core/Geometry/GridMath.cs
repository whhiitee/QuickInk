using QuickInk.Core.Models;

namespace QuickInk.Core.Geometry;

/// <summary>
/// Grid cell calculations, snapping, and shape measurements in physical pixel coordinates.
/// </summary>
public static class GridMath
{
    public static double CellPx(double cellDip, double dpiScale) =>
        cellDip * Math.Max(0.25, dpiScale);

    public static StrokePoint SnapToGrid(StrokePoint p, MonitorBounds m, double cellDip)
    {
        var cx = CellPx(cellDip, m.DpiScaleX);
        var cy = CellPx(cellDip, m.DpiScaleY);
        var x = m.LeftPx + Math.Round((p.X - m.LeftPx) / cx) * cx;
        var y = m.TopPx + Math.Round((p.Y - m.TopPx) / cy) * cy;
        return new StrokePoint(x, y, p.Pressure);
    }

    public static (double LengthCells, double AngleDeg) Measure(StrokePoint a, StrokePoint b, double cellPx)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var dist = Math.Sqrt(dx * dx + dy * dy);
        var lengthCells = cellPx > 1e-6 ? dist / cellPx : 0.0;
        if (dist <= 1e-6)
            return (0.0, 0.0);

        var deg = Math.Atan2(-dy, dx) * (180.0 / Math.PI);
        var normalized = ((deg % 180.0) + 180.0) % 180.0;
        return (lengthCells, normalized);
    }
}
