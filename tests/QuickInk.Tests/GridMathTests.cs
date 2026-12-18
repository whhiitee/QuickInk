using QuickInk.Core.Geometry;
using QuickInk.Core.Models;

namespace QuickInk.Tests;

public sealed class GridMathTests
{
    [Fact]
    public void SnapToGrid_RespectsMonitorOriginAndDpiScale()
    {
        var monitor = new MonitorBounds("M", 1920, 0, 1920, 1080, 1.5, 1.5, false);
        var cellPx = GridMath.CellPx(24.0, monitor.DpiScaleX);
        Assert.Equal(36.0, cellPx, precision: 6);

        var snapped = GridMath.SnapToGrid(new StrokePoint(1970, 70, 0.8f), monitor, 24.0);
        Assert.Equal(1956.0, snapped.X, precision: 6);
        Assert.Equal(72.0, snapped.Y, precision: 6);
        Assert.Equal(0.8f, snapped.Pressure);
    }

    [Fact]
    public void Measure_ComputesCellLengthAndAngle()
    {
        var (len, angle) = GridMath.Measure(new StrokePoint(0, 0), new StrokePoint(30, 40), 10.0);
        Assert.Equal(5.0, len, precision: 6);
        // Screen Y points down, so dy = +40 means -40 in math Y; atan2(-40, 30) ~ -53.13 -> normalized [0,180) = 126.87
        Assert.InRange(angle, 126.86, 126.88);

        var (hLen, hAngle) = GridMath.Measure(new StrokePoint(0, 0), new StrokePoint(50, 0), 25.0);
        Assert.Equal(2.0, hLen, precision: 6);
        Assert.Equal(0.0, hAngle, precision: 6);

        var (_, vAngle) = GridMath.Measure(new StrokePoint(0, 0), new StrokePoint(0, -40), 10.0);
        Assert.Equal(90.0, vAngle, precision: 6);
    }
}
