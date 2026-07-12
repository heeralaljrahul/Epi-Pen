namespace EpicInk.Core.Models;

/// <summary>
/// A freehand stroke or a two-point shape (line, rectangle, ellipse, arrow).
/// For shapes only the first and last point are meaningful.
/// </summary>
public sealed class Stroke : AnnotationBase
{
    private readonly List<StrokePoint> _points;
    private RectD _cachedBounds;
    private bool _boundsValid;

    /// <summary>Creates a stroke with an initial point capacity that avoids early list growth.</summary>
    public Stroke(int initialCapacity = 64)
    {
        _points = new List<StrokePoint>(initialCapacity);
    }

    /// <summary>Which tool produced the stroke; determines how it is rendered.</summary>
    public ToolType Tool { get; init; } = ToolType.Pen;

    /// <summary>Stroke thickness in device-independent pixels.</summary>
    public double Thickness { get; init; } = 4.0;

    /// <summary>The recorded input samples, in order.</summary>
    public IReadOnlyList<StrokePoint> Points => _points;

    /// <summary>Whether this stroke is a two-point shape rather than freehand ink.</summary>
    public bool IsShape => Tool is ToolType.Line or ToolType.Rectangle or ToolType.Ellipse or ToolType.Arrow;

    /// <summary>
    /// Appends an input sample. Points closer than 1 px to the previous sample are
    /// dropped to keep memory usage and re-rendering cost low.
    /// </summary>
    /// <returns><c>true</c> when the point was accepted.</returns>
    public bool AddPoint(in StrokePoint point)
    {
        if (_points.Count > 0 && !IsShape)
        {
            StrokePoint last = _points[^1];
            double dx = point.X - last.X;
            double dy = point.Y - last.Y;
            if (dx * dx + dy * dy < 1.0)
            {
                return false;
            }
        }

        _points.Add(point);
        _boundsValid = false;
        return true;
    }

    /// <summary>
    /// Replaces the shape end point during a live two-point shape preview.
    /// The start point (index 0) is preserved.
    /// </summary>
    public void SetShapeEndPoint(in StrokePoint point)
    {
        if (_points.Count == 0)
        {
            _points.Add(point);
        }
        else if (_points.Count == 1)
        {
            _points.Add(point);
        }
        else
        {
            _points[^1] = point;
        }

        _boundsValid = false;
    }

    /// <inheritdoc />
    public override RectD GetBounds()
    {
        if (_boundsValid)
        {
            return _cachedBounds;
        }

        if (_points.Count == 0)
        {
            return RectD.Empty;
        }

        double minX = double.MaxValue, minY = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue;
        foreach (StrokePoint p in _points)
        {
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
        }

        _cachedBounds = new RectD(minX, minY, maxX - minX, maxY - minY).Inflate(Thickness / 2);
        _boundsValid = true;
        return _cachedBounds;
    }

    /// <inheritdoc />
    public override bool HitTest(in PointD point, double radius)
    {
        if (_points.Count == 0 || !GetBounds().Inflate(radius).Contains(point))
        {
            return false;
        }

        // Shapes: rectangles/ellipses are outlines, so test their border region rather
        // than the filled bounds; lines/arrows are tested as segments below.
        if (Tool is ToolType.Rectangle or ToolType.Ellipse)
        {
            RectD b = GetBounds();
            return b.Contains(point) && !b.Inflate(-(Thickness + radius)).Contains(point);
        }

        double hitDistance = radius + Thickness / 2;

        if (_points.Count == 1)
        {
            return _points[0].Position.DistanceTo(point) <= hitDistance;
        }

        for (int i = 1; i < _points.Count; i++)
        {
            if (DistanceToSegment(point, _points[i - 1].Position, _points[i].Position) <= hitDistance)
            {
                return true;
            }
        }

        return false;
    }

    private static double DistanceToSegment(in PointD p, in PointD a, in PointD b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double lengthSquared = dx * dx + dy * dy;
        if (lengthSquared == 0)
        {
            return p.DistanceTo(a);
        }

        double t = Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSquared, 0, 1);
        var projection = new PointD(a.X + t * dx, a.Y + t * dy);
        return p.DistanceTo(projection);
    }
}
