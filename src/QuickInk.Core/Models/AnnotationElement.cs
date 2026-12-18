namespace QuickInk.Core.Models;

/// <summary>
/// Base class for persistent annotation elements stored in an <see cref="Document.AnnotationDocument"/>.
/// Coordinates are in virtual-screen physical pixels.
/// </summary>
public abstract record AnnotationElement(
    Guid Id,
    AnnotationColor Color,
    double Thickness,
    double Opacity);

/// <summary>
/// Freehand ink or highlighter stroke.
/// </summary>
public sealed record StrokeElement(
    Guid Id,
    AnnotationColor Color,
    double Thickness,
    double Opacity,
    IReadOnlyList<StrokePoint> Points,
    bool IsHighlighter,
    bool UsePressure) : AnnotationElement(Id, Color, Thickness, Opacity);

/// <summary>
/// Geometric annotation shape (Line, Arrow, Rectangle, Ellipse).
/// </summary>
public sealed record ShapeElement(
    Guid Id,
    AnnotationColor Color,
    double Thickness,
    double Opacity,
    ToolType ShapeType,
    StrokePoint Start,
    StrokePoint End,
    bool Dashed = false) : AnnotationElement(Id, Color, Thickness, Opacity);

/// <summary>
/// Multi-vertex polyline or closed polygon annotation.
/// </summary>
public sealed record PolygonElement(
    Guid Id,
    AnnotationColor Color,
    double Thickness,
    double Opacity,
    IReadOnlyList<StrokePoint> Vertices,
    bool Closed,
    bool Dashed = false) : AnnotationElement(Id, Color, Thickness, Opacity);

/// <summary>
/// Cartesian coordinate axes with unit ticks. Origin, HalfWidth, HalfHeight, and UnitPx are in virtual-screen physical pixels.
/// </summary>
public sealed record AxesElement(
    Guid Id,
    AnnotationColor Color,
    double Thickness,
    double Opacity,
    StrokePoint Origin,
    double HalfWidth,
    double HalfHeight,
    double UnitPx) : AnnotationElement(Id, Color, Thickness, Opacity);

/// <summary>
/// On-screen text annotation.
/// </summary>
public sealed record TextElement(
    Guid Id,
    AnnotationColor Color,
    double FontSize,
    string Text,
    double X,
    double Y) : AnnotationElement(Id, Color, FontSize, 1.0);

/// <summary>
/// Ephemeral laser pointer stroke that fades out after a short duration.
/// </summary>
public sealed record LaserStroke(
    Guid Id,
    AnnotationColor Color,
    double Thickness,
    IReadOnlyList<StrokePoint> Points,
    DateTimeOffset CreatedAtUtc)
{
    public double GetOpacity(DateTimeOffset nowUtc, TimeSpan fadeDuration)
    {
        if (fadeDuration <= TimeSpan.Zero)
            return 0.0;

        var elapsed = nowUtc - CreatedAtUtc;
        if (elapsed <= TimeSpan.Zero)
            return 1.0;

        var ratio = 1.0 - (elapsed.TotalMilliseconds / fadeDuration.TotalMilliseconds);
        return Math.Clamp(ratio, 0.0, 1.0);
    }

    public bool IsExpired(DateTimeOffset nowUtc, TimeSpan fadeDuration) =>
        GetOpacity(nowUtc, fadeDuration) <= 0.001;
}
