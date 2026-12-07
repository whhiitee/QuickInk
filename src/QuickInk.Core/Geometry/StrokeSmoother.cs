using QuickInk.Core.Models;

namespace QuickInk.Core.Geometry;

public readonly record struct QuadraticSegment(
    StrokePoint Start,
    StrokePoint Control,
    StrokePoint End,
    float StartPressure,
    float EndPressure);

/// <summary>
/// Stroke point filtering, midpoint quadratic curve smoothing, and Shift-constrained shape geometry.
/// </summary>
public static class StrokeSmoother
{
    public static IReadOnlyList<StrokePoint> FilterPoints(IReadOnlyList<StrokePoint> points, double minDistance = 1.5)
    {
        if (points.Count <= 2)
            return [.. points];

        var filtered = new List<StrokePoint>(points.Count) { points[0] };
        var lastKept = points[0];

        for (var i = 1; i < points.Count - 1; i++)
        {
            if (lastKept.DistanceTo(points[i]) >= minDistance)
            {
                filtered.Add(points[i]);
                lastKept = points[i];
            }
        }

        filtered.Add(points[^1]);
        return filtered;
    }

    /// <summary>
    /// Converts a sequence of points into smooth quadratic Bezier segments via midpoint interpolation.
    /// </summary>
    public static IReadOnlyList<QuadraticSegment> ComputeSmoothSegments(IReadOnlyList<StrokePoint> points)
    {
        if (points.Count < 2)
            return [];

        if (points.Count == 2)
        {
            var mid = Midpoint(points[0], points[1]);
            return [new QuadraticSegment(points[0], mid, points[1], points[0].Pressure, points[1].Pressure)];
        }

        var segments = new List<QuadraticSegment>(points.Count - 1);
        var currentStart = points[0];

        for (var i = 1; i < points.Count - 1; i++)
        {
            var control = points[i];
            var nextMid = Midpoint(points[i], points[i + 1]);
            segments.Add(new QuadraticSegment(
                currentStart,
                control,
                nextMid,
                currentStart.Pressure,
                nextMid.Pressure));
            currentStart = nextMid;
        }

        var last = points[^1];
        segments.Add(new QuadraticSegment(
            currentStart,
            Midpoint(currentStart, last),
            last,
            currentStart.Pressure,
            last.Pressure));

        return segments;
    }

    /// <summary>
    /// Constrains the end point when Shift is held (45-degree snap for lines/arrows, 1:1 aspect ratio for boxes/ellipses).
    /// </summary>
    public static StrokePoint ConstrainShapeEnd(StrokePoint start, StrokePoint end, ToolType shapeType, bool keepAspect)
    {
        if (!keepAspect)
            return end;

        var dx = end.X - start.X;
        var dy = end.Y - start.Y;

        if (shapeType is ToolType.Rectangle or ToolType.Ellipse)
        {
            var side = Math.Max(Math.Abs(dx), Math.Abs(dy));
            var sx = dx >= 0 ? 1.0 : -1.0;
            var sy = dy >= 0 ? 1.0 : -1.0;
            return new StrokePoint(start.X + sx * side, start.Y + sy * side, end.Pressure);
        }

        if (shapeType is ToolType.Line or ToolType.Arrow or ToolType.Pen or ToolType.Highlighter)
        {
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-6)
                return end;

            var angle = Math.Atan2(dy, dx);
            var snappedAngle = Math.Round(angle / (Math.PI / 4.0)) * (Math.PI / 4.0);
            return new StrokePoint(
                start.X + len * Math.Cos(snappedAngle),
                start.Y + len * Math.Sin(snappedAngle),
                end.Pressure);
        }

        return end;
    }

    private static StrokePoint Midpoint(StrokePoint a, StrokePoint b) =>
        new((a.X + b.X) * 0.5, (a.Y + b.Y) * 0.5, (a.Pressure + b.Pressure) * 0.5f);
}
