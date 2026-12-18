using QuickInk.Core.Geometry;
using QuickInk.Core.Models;

namespace QuickInk.Tests;

public sealed class GeometryTests
{
    [Fact]
    public void PhysicalAndMonitorDip_MixedDpiMonitors_ConvertAccurately()
    {
        // Primary monitor at (0,0) 1920x1080 @ 100%, secondary to the right at (1920,0) 3840x2160 @ 150%
        var primary = new MonitorBounds("DISPLAY1", 0, 0, 1920, 1080, 1.0, 1.0, true);
        var secondary = new MonitorBounds("DISPLAY2", 1920, 0, 3840, 2160, 1.5, 1.5, false);

        // Point 300px into secondary monitor in physical coordinates = 1920 + 300 = 2220
        var localDip = CoordinateTransform.PhysicalToMonitorDip(2220, 150, secondary);
        Assert.Equal(200.0, localDip.X, 4);
        Assert.Equal(100.0, localDip.Y, 4);

        var backToPhysical = CoordinateTransform.MonitorDipToPhysical(localDip.X, localDip.Y, secondary, 0.75f);
        Assert.Equal(2220.0, backToPhysical.X, 4);
        Assert.Equal(150.0, backToPhysical.Y, 4);
        Assert.Equal(0.75f, backToPhysical.Pressure);

        // Primary remains 1:1
        var primaryDip = CoordinateTransform.PhysicalToMonitorDip(500, 300, primary);
        Assert.Equal(500.0, primaryDip.X, 4);
        Assert.Equal(300.0, primaryDip.Y, 4);
    }

    [Fact]
    public void StrokeSmoother_FiltersClosePointsAndGeneratesSmoothSegments()
    {
        var raw = new List<StrokePoint>
        {
            new(0, 0),
            new(0.2, 0.2),
            new(10, 0),
            new(20, 10),
            new(30, 10)
        };

        var filtered = StrokeSmoother.FilterPoints(raw, minDistance: 1.5);
        Assert.Equal(4, filtered.Count);

        var segments = StrokeSmoother.ComputeSmoothSegments(filtered);
        Assert.Equal(3, segments.Count);
        Assert.Equal(filtered[0], segments[0].Start);
        Assert.Equal(filtered[^1], segments[^1].End);
    }

    [Fact]
    public void ConstrainShapeEnd_ShiftHeld_SnapsRectToSquareAndLineTo45Degrees()
    {
        var start = new StrokePoint(100, 100);
        var rectEnd = StrokeSmoother.ConstrainShapeEnd(start, new StrokePoint(180, 130), ToolType.Rectangle, keepAspect: true);
        Assert.Equal(180.0, rectEnd.X, 3);
        Assert.Equal(180.0, rectEnd.Y, 3);

        var lineEnd = StrokeSmoother.ConstrainShapeEnd(start, new StrokePoint(200, 110), ToolType.Line, keepAspect: true);
        Assert.Equal(100.0, lineEnd.Y, 2); // snapped to 0 degrees
        Assert.True(lineEnd.X > 195.0);
    }

    [Fact]
    public void HitTester_DetectsStrokesShapesAndText()
    {
        var stroke = new StrokeElement(
            Guid.NewGuid(), AnnotationColor.Red, 4.0, 1.0,
            [new(10, 10), new(100, 10)], false, false);
        Assert.True(HitTester.HitTest(stroke, 55, 14));
        Assert.False(HitTester.HitTest(stroke, 55, 40));

        var rect = new ShapeElement(
            Guid.NewGuid(), AnnotationColor.SkyBlue, 4.0, 1.0,
            ToolType.Rectangle, new(100, 100), new(300, 200));
        Assert.True(HitTester.HitTest(rect, 100, 150)); // on edge
        Assert.False(HitTester.HitTest(rect, 200, 150)); // far inside hollow rect

        var ellipse = new ShapeElement(
            Guid.NewGuid(), AnnotationColor.Emerald, 4.0, 1.0,
            ToolType.Ellipse, new(0, 0), new(200, 200));
        Assert.True(HitTester.HitTest(ellipse, 100, 2)); // near top edge
        Assert.False(HitTester.HitTest(ellipse, 100, 100)); // center

        var text = new TextElement(Guid.NewGuid(), AnnotationColor.White, 20, "Hello", 50, 50);
        Assert.True(HitTester.HitTest(text, 65, 60));
        Assert.False(HitTester.HitTest(text, 500, 500));

        var openPoly = new PolygonElement(
            Guid.NewGuid(), AnnotationColor.Red, 4.0, 1.0,
            [new(0, 0), new(100, 0), new(100, 100)], Closed: false);
        Assert.True(HitTester.HitTest(openPoly, 50, 2));
        Assert.False(HitTester.HitTest(openPoly, 50, 50)); // closing edge is absent when Closed=false

        var closedPoly = openPoly with { Closed = true };
        Assert.True(HitTester.HitTest(closedPoly, 50, 50)); // on closing edge (100,100)-(0,0)

        var axes = new AxesElement(
            Guid.NewGuid(), AnnotationColor.White, 2.0, 1.0,
            new StrokePoint(200, 200), HalfWidth: 100, HalfHeight: 80, UnitPx: 20);
        Assert.True(HitTester.HitTest(axes, 250, 202));  // near X axis
        Assert.True(HitTester.HitTest(axes, 198, 150));  // near Y axis
        Assert.False(HitTester.HitTest(axes, 250, 150)); // off both axes
    }
}
