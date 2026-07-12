namespace EpicInk.Core.Models;

/// <summary>
/// A 2D point in device-independent pixels. Kept in Core so the domain model
/// carries no dependency on any UI framework.
/// </summary>
public readonly record struct PointD(double X, double Y)
{
    /// <summary>Euclidean distance to another point.</summary>
    public double DistanceTo(in PointD other)
    {
        double dx = X - other.X;
        double dy = Y - other.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>
/// An axis-aligned rectangle in device-independent pixels.
/// </summary>
public readonly record struct RectD(double X, double Y, double Width, double Height)
{
    /// <summary>An empty rectangle at the origin.</summary>
    public static readonly RectD Empty = new(0, 0, 0, 0);

    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;

    /// <summary>Whether the rectangle contains the given point (inclusive).</summary>
    public bool Contains(in PointD p) =>
        p.X >= Left && p.X <= Right && p.Y >= Top && p.Y <= Bottom;

    /// <summary>Returns this rectangle grown by <paramref name="amount"/> on every side.</summary>
    public RectD Inflate(double amount) =>
        new(X - amount, Y - amount, Width + amount * 2, Height + amount * 2);

    /// <summary>Returns the smallest rectangle containing both rectangles.</summary>
    public RectD Union(in RectD other)
    {
        double left = Math.Min(Left, other.Left);
        double top = Math.Min(Top, other.Top);
        double right = Math.Max(Right, other.Right);
        double bottom = Math.Max(Bottom, other.Bottom);
        return new RectD(left, top, right - left, bottom - top);
    }

    /// <summary>Creates a normalized rectangle from two arbitrary corner points.</summary>
    public static RectD FromPoints(in PointD a, in PointD b)
    {
        double left = Math.Min(a.X, b.X);
        double top = Math.Min(a.Y, b.Y);
        return new RectD(left, top, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }
}
