using System.Globalization;
using System.Windows;
using System.Windows.Media;
using QuickInk.Core.Document;
using QuickInk.Core.Geometry;
using QuickInk.Core.Models;

namespace QuickInk.App.Overlay;

/// <summary>
/// High-speed retained vector canvas rendering annotations, live previews, and fading laser strokes
/// for a single monitor in its native DPI space.
/// </summary>
public sealed class AnnotationCanvas : FrameworkElement
{
    private readonly VisualCollection _visuals;
    private readonly DrawingVisual _drawingVisual = new();

    private AnnotationDocument? _document;
    private MonitorBounds _monitor;
    private AnnotationElement? _previewElement;
    private LaserStroke? _previewLaser;
    private Point? _eraserCursorDip;
    private double _eraserRadiusDip = 12.0;
    private TimeSpan _laserFadeDuration = TimeSpan.FromMilliseconds(1200);

    public AnnotationCanvas()
    {
        _visuals = new VisualCollection(this) { _drawingVisual };
        IsHitTestVisible = false;
    }

    protected override int VisualChildrenCount => _visuals.Count;

    protected override Visual GetVisualChild(int index) => _visuals[index];

    public void Configure(AnnotationDocument document, MonitorBounds monitor, TimeSpan laserFadeDuration)
    {
        if (_document is not null)
            _document.Changed -= OnDocumentChanged;

        _document = document;
        _monitor = monitor;
        _laserFadeDuration = laserFadeDuration;
        _document.Changed += OnDocumentChanged;
        RenderNow();
    }

    public void UpdateLaserFadeDuration(TimeSpan duration)
    {
        _laserFadeDuration = duration;
    }

    public void SetPreview(AnnotationElement? previewElement, LaserStroke? previewLaser = null)
    {
        _previewElement = previewElement;
        _previewLaser = previewLaser;
        RenderNow();
    }

    public void SetEraserCursor(Point? dipPosition, double radiusDip = 12.0)
    {
        _eraserCursorDip = dipPosition;
        _eraserRadiusDip = radiusDip;
        RenderNow();
    }

    public void Detach()
    {
        if (_document is not null)
        {
            _document.Changed -= OnDocumentChanged;
            _document = null;
        }
    }

    private void OnDocumentChanged(object? sender, EventArgs e)
    {
        RenderNow();
    }

    public void RenderNow()
    {
        using var dc = _drawingVisual.RenderOpen();
        var now = DateTimeOffset.UtcNow;

        if (_document is not null)
        {
            foreach (var element in _document.Elements)
                DrawElement(dc, element);

            foreach (var laser in _document.LaserStrokes)
                DrawLaser(dc, laser, now);
        }

        if (_previewElement is not null)
            DrawElement(dc, _previewElement);

        if (_previewLaser is not null)
            DrawLaser(dc, _previewLaser, now);

        if (_eraserCursorDip is { } cursor)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(210, 255, 255, 255)), 1.5);
            var fill = new SolidColorBrush(Color.FromArgb(40, 239, 68, 68));
            dc.DrawEllipse(fill, pen, cursor, _eraserRadiusDip, _eraserRadiusDip);
        }
    }

    private void DrawElement(DrawingContext dc, AnnotationElement element)
    {
        switch (element)
        {
            case StrokeElement stroke:
                DrawStroke(dc, stroke);
                break;
            case ShapeElement shape:
                DrawShape(dc, shape);
                break;
            case TextElement text:
                DrawText(dc, text);
                break;
        }
    }

    private void DrawStroke(DrawingContext dc, StrokeElement stroke)
    {
        if (stroke.Points.Count == 0)
            return;

        var color = ToMediaColor(stroke.Color, stroke.Opacity);
        var brush = new SolidColorBrush(color);
        brush.Freeze();

        if (stroke.Points.Count == 1)
        {
            var pt = ToDip(stroke.Points[0]);
            var r = stroke.Thickness * 0.5;
            dc.DrawEllipse(brush, null, pt, r, r);
            return;
        }

        var hasVariedPressure = stroke.UsePressure && !stroke.IsHighlighter && HasPressureVariation(stroke.Points);
        if (hasVariedPressure)
        {
            for (var i = 0; i < stroke.Points.Count - 1; i++)
            {
                var p0 = stroke.Points[i];
                var p1 = stroke.Points[i + 1];
                var avgPressure = Math.Clamp((p0.Pressure + p1.Pressure) * 0.5f, 0.15f, 1.5f);
                var w = Math.Max(1.0, stroke.Thickness * (0.45 + avgPressure * 1.1));
                var pen = CreatePen(brush, w, stroke.IsHighlighter);
                dc.DrawLine(pen, ToDip(p0), ToDip(p1));
            }
            return;
        }

        var smoothed = StrokeSmoother.ComputeSmoothSegments(stroke.Points);
        if (smoothed.Count == 0)
            return;

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(ToDip(smoothed[0].Start), isFilled: false, isClosed: false);
            foreach (var seg in smoothed)
            {
                ctx.QuadraticBezierTo(ToDip(seg.Control), ToDip(seg.End), isStroked: true, isSmoothJoin: true);
            }
        }
        geometry.Freeze();

        var strokePen = CreatePen(brush, stroke.Thickness, stroke.IsHighlighter);
        dc.DrawGeometry(null, strokePen, geometry);
    }

    private void DrawShape(DrawingContext dc, ShapeElement shape)
    {
        var start = ToDip(shape.Start);
        var end = ToDip(shape.End);
        var color = ToMediaColor(shape.Color, shape.Opacity);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var pen = CreatePen(brush, shape.Thickness, isHighlighter: false);

        switch (shape.ShapeType)
        {
            case ToolType.Line:
                dc.DrawLine(pen, start, end);
                break;

            case ToolType.Arrow:
                DrawArrow(dc, brush, pen, start, end, shape.Thickness);
                break;

            case ToolType.Rectangle:
            {
                var rect = new Rect(start, end);
                dc.DrawRoundedRectangle(null, pen, rect, 3.0, 3.0);
                break;
            }

            case ToolType.Ellipse:
            {
                var rect = new Rect(start, end);
                var center = new Point((rect.Left + rect.Right) * 0.5, (rect.Top + rect.Bottom) * 0.5);
                dc.DrawEllipse(null, pen, center, rect.Width * 0.5, rect.Height * 0.5);
                break;
            }
        }
    }

    private static void DrawArrow(DrawingContext dc, Brush brush, Pen pen, Point start, Point end, double thickness)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 2.0)
        {
            dc.DrawLine(pen, start, end);
            return;
        }

        var headLen = Math.Clamp(thickness * 3.6, 12.0, Math.Min(38.0, length * 0.65));
        var headWidth = headLen * 0.62;
        var angle = Math.Atan2(dy, dx);

        var shaftEnd = new Point(
            end.X - (headLen * 0.72) * Math.Cos(angle),
            end.Y - (headLen * 0.72) * Math.Sin(angle));

        dc.DrawLine(pen, start, shaftEnd);

        var leftWing = new Point(
            end.X - headLen * Math.Cos(angle - Math.Atan2(headWidth * 0.5, headLen)),
            end.Y - headLen * Math.Sin(angle - Math.Atan2(headWidth * 0.5, headLen)));

        var rightWing = new Point(
            end.X - headLen * Math.Cos(angle + Math.Atan2(headWidth * 0.5, headLen)),
            end.Y - headLen * Math.Sin(angle + Math.Atan2(headWidth * 0.5, headLen)));

        var headGeom = new StreamGeometry();
        using (var ctx = headGeom.Open())
        {
            ctx.BeginFigure(end, isFilled: true, isClosed: true);
            ctx.LineTo(leftWing, isStroked: false, isSmoothJoin: false);
            ctx.LineTo(rightWing, isStroked: false, isSmoothJoin: false);
        }
        headGeom.Freeze();
        dc.DrawGeometry(brush, null, headGeom);
    }

    private void DrawText(DrawingContext dc, TextElement text)
    {
        if (string.IsNullOrWhiteSpace(text.Text))
            return;

        var origin = ToDip(new StrokePoint(text.X, text.Y));
        var pixelsPerDip = Math.Max(1.0, _monitor.DpiScaleX);
        var foreground = new SolidColorBrush(ToMediaColor(text.Color, 1.0));
        foreground.Freeze();

        var formatted = new FormattedText(
            text.Text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
            text.FontSize,
            foreground,
            pixelsPerDip);

        var pillRect = new Rect(origin.X - 8, origin.Y - 4, formatted.Width + 16, formatted.Height + 8);
        var pillBrush = new SolidColorBrush(Color.FromArgb(205, 18, 18, 22));
        pillBrush.Freeze();
        var pillPen = new Pen(new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)), 1.0);
        pillPen.Freeze();

        dc.DrawRoundedRectangle(pillBrush, pillPen, pillRect, 6.0, 6.0);
        dc.DrawText(formatted, origin);
    }

    private void DrawLaser(DrawingContext dc, LaserStroke laser, DateTimeOffset nowUtc)
    {
        if (laser.Points.Count < 2)
            return;

        var opacity = laser.GetOpacity(nowUtc, _laserFadeDuration);
        if (opacity <= 0.01)
            return;

        var smoothed = StrokeSmoother.ComputeSmoothSegments(laser.Points);
        if (smoothed.Count == 0)
            return;

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(ToDip(smoothed[0].Start), isFilled: false, isClosed: false);
            foreach (var seg in smoothed)
            {
                ctx.QuadraticBezierTo(ToDip(seg.Control), ToDip(seg.End), isStroked: true, isSmoothJoin: true);
            }
        }
        geometry.Freeze();

        // Outer glow
        var glowBrush = new SolidColorBrush(ToMediaColor(laser.Color, opacity * 0.35));
        glowBrush.Freeze();
        var glowPen = CreatePen(glowBrush, laser.Thickness * 2.5, isHighlighter: false);
        dc.DrawGeometry(null, glowPen, geometry);

        // Bright white-hot core
        var coreBrush = new SolidColorBrush(Color.FromArgb((byte)(255 * opacity), 255, 245, 248));
        coreBrush.Freeze();
        var corePen = CreatePen(coreBrush, Math.Max(2.0, laser.Thickness * 0.65), isHighlighter: false);
        dc.DrawGeometry(null, corePen, geometry);
    }

    private Point ToDip(StrokePoint physicalPoint)
    {
        var dip = CoordinateTransform.PhysicalToMonitorDip(physicalPoint.X, physicalPoint.Y, _monitor);
        return new Point(dip.X, dip.Y);
    }

    private static Color ToMediaColor(AnnotationColor c, double opacity)
    {
        var a = (byte)Math.Clamp(Math.Round(c.A * opacity), 0, 255);
        return Color.FromArgb(a, c.R, c.G, c.B);
    }

    private static Pen CreatePen(Brush brush, double thickness, bool isHighlighter)
    {
        var cap = isHighlighter ? PenLineCap.Flat : PenLineCap.Round;
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = cap,
            EndLineCap = cap,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        return pen;
    }

    private static bool HasPressureVariation(IReadOnlyList<StrokePoint> points)
    {
        var first = points[0].Pressure;
        for (var i = 1; i < points.Count; i++)
        {
            if (Math.Abs(points[i].Pressure - first) > 0.03f)
                return true;
        }
        return false;
    }
}
