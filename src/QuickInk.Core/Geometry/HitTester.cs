using QuickInk.Core.Models;

namespace QuickInk.Core.Geometry;

/// <summary>
/// Geometry hit-testing for stroke-level erasing in virtual physical pixel coordinates.
/// </summary>
public static class HitTester
{
    public static double DistanceToSegment(double px, double py, double x1, double y1, double x2, double y2)
    {
        var dx = x2 - x1;
        var dy = y2 - y1;
        var lenSq = dx * dx + dy * dy;

        if (lenSq <= 1e-9)
        {
            var ex = px - x1;
            var ey = py - y1;
            return Math.Sqrt(ex * ex + ey * ey);
        }

        var t = ((px - x1) * dx + (py - y1) * dy) / lenSq;
        t = Math.Clamp(t, 0.0, 1.0);

        var projX = x1 + t * dx;
        var projY = y1 + t * dy;
        var distX = px - projX;
        var distY = py - projY;
        return Math.Sqrt(distX * distX + distY * distY);
    }

    public static bool HitTest(AnnotationElement element, double x, double y, double tolerance = 10.0)
    {
        var radius = Math.Max(tolerance, element.Thickness * 0.5 + 6.0);

        return element switch
        {
            StrokeElement stroke => HitTestStroke(stroke, x, y, radius),
            ShapeElement shape => HitTestShape(shape, x, y, radius),
            PolygonElement polygon => HitTestPolygon(polygon, x, y, radius),
            AxesElement axes => HitTestAxes(axes, x, y, radius),
            TextElement text => HitTestText(text, x, y, tolerance),
            _ => false
        };
    }

    private static bool HitTestStroke(StrokeElement stroke, double x, double y, double radius)
    {
        var pts = stroke.Points;
        if (pts.Count == 0)
            return false;

        if (pts.Count == 1)
            return pts[0].DistanceTo(new StrokePoint(x, y)) <= radius;

        for (var i = 0; i < pts.Count - 1; i++)
        {
            if (DistanceToSegment(x, y, pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y) <= radius)
                return true;
        }

        return false;
    }

    private static bool HitTestShape(ShapeElement shape, double x, double y, double radius)
    {
        if (shape.ShapeType is ToolType.Line or ToolType.Arrow)
        {
            return DistanceToSegment(x, y, shape.Start.X, shape.Start.Y, shape.End.X, shape.End.Y) <= radius;
        }

        var left = Math.Min(shape.Start.X, shape.End.X);
        var right = Math.Max(shape.Start.X, shape.End.X);
        var top = Math.Min(shape.Start.Y, shape.End.Y);
        var bottom = Math.Max(shape.Start.Y, shape.End.Y);

        if (shape.ShapeType == ToolType.Rectangle)
        {
            return DistanceToSegment(x, y, left, top, right, top) <= radius ||
                   DistanceToSegment(x, y, right, top, right, bottom) <= radius ||
                   DistanceToSegment(x, y, right, bottom, left, bottom) <= radius ||
                   DistanceToSegment(x, y, left, bottom, left, top) <= radius;
        }

        if (shape.ShapeType == ToolType.Ellipse)
        {
            var cx = (left + right) * 0.5;
            var cy = (top + bottom) * 0.5;
            var rx = Math.Max(1.0, (right - left) * 0.5);
            var ry = Math.Max(1.0, (bottom - top) * 0.5);

            // Normalized ellipse distance approximation
            var nx = (x - cx) / rx;
            var ny = (y - cy) / ry;
            var normDist = Math.Sqrt(nx * nx + ny * ny);
            var avgRadius = (rx + ry) * 0.5;
            var radialError = Math.Abs(normDist - 1.0) * avgRadius;
            return radialError <= radius;
        }

        return false;
    }

    private static bool HitTestPolygon(PolygonElement polygon, double x, double y, double radius)
    {
        var verts = polygon.Vertices;
        if (verts.Count == 0)
            return false;

        if (verts.Count == 1)
            return verts[0].DistanceTo(new StrokePoint(x, y)) <= radius;

        for (var i = 0; i < verts.Count - 1; i++)
        {
            if (DistanceToSegment(x, y, verts[i].X, verts[i].Y, verts[i + 1].X, verts[i + 1].Y) <= radius)
                return true;
        }

        if (polygon.Closed && verts.Count >= 3)
        {
            if (DistanceToSegment(x, y, verts[^1].X, verts[^1].Y, verts[0].X, verts[0].Y) <= radius)
                return true;
        }

        return false;
    }

    private static bool HitTestAxes(AxesElement axes, double x, double y, double radius)
    {
        var ox = axes.Origin.X;
        var oy = axes.Origin.Y;
        return DistanceToSegment(x, y, ox - axes.HalfWidth, oy, ox + axes.HalfWidth, oy) <= radius ||
               DistanceToSegment(x, y, ox, oy - axes.HalfHeight, ox, oy + axes.HalfHeight) <= radius;
    }

    private static bool HitTestText(TextElement text, double x, double y, double tolerance)
    {
        var estimatedWidth = Math.Max(40.0, text.Text.Length * text.FontSize * 0.62);
        var lines = text.Text.Split('\n').Length;
        var estimatedHeight = Math.Max(24.0, lines * text.FontSize * 1.4);

        return x >= text.X - tolerance &&
               x <= text.X + estimatedWidth + tolerance &&
               y >= text.Y - tolerance &&
               y <= text.Y + estimatedHeight + tolerance;
    }
}
