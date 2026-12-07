using System.Globalization;

namespace QuickInk.Core.Models;

/// <summary>
/// Platform-independent ARGB color representation.
/// </summary>
public readonly record struct AnnotationColor(byte A, byte R, byte G, byte B)
{
    public static readonly AnnotationColor Red = new(255, 239, 68, 68);
    public static readonly AnnotationColor Amber = new(255, 245, 158, 11);
    public static readonly AnnotationColor Emerald = new(255, 16, 185, 129);
    public static readonly AnnotationColor SkyBlue = new(255, 59, 130, 246);
    public static readonly AnnotationColor Violet = new(255, 139, 92, 246);
    public static readonly AnnotationColor White = new(255, 255, 255, 255);
    public static readonly AnnotationColor LaserPink = new(255, 255, 46, 85);

    public AnnotationColor WithAlpha(byte alpha) => new(alpha, R, G, B);

    public string ToHex() => $"#{A:X2}{R:X2}{G:X2}{B:X2}";

    public static bool TryFromHex(string? hex, out AnnotationColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
            return false;

        var span = hex.AsSpan().Trim();
        if (span.StartsWith('#'))
            span = span[1..];

        if (span.Length == 6)
        {
            if (byte.TryParse(span[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) &&
                byte.TryParse(span[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) &&
                byte.TryParse(span[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
            {
                color = new AnnotationColor(255, r, g, b);
                return true;
            }
            return false;
        }

        if (span.Length == 8)
        {
            if (byte.TryParse(span[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var a) &&
                byte.TryParse(span[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) &&
                byte.TryParse(span[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) &&
                byte.TryParse(span[6..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
            {
                color = new AnnotationColor(a, r, g, b);
                return true;
            }
        }

        return false;
    }

    public static AnnotationColor FromHexOrDefault(string? hex, AnnotationColor fallback) =>
        TryFromHex(hex, out var color) ? color : fallback;
}
