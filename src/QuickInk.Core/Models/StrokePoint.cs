namespace QuickInk.Core.Models;

/// <summary>
/// A point in virtual-screen physical pixel coordinates with optional stylus pressure [0..1].
/// </summary>
public readonly record struct StrokePoint(double X, double Y, float Pressure = 0.5f)
{
    public double DistanceTo(StrokePoint other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
