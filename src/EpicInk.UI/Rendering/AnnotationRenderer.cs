using System.Globalization;
using System.Windows;
using System.Windows.Media;
using EpicInk.Core.Models;

namespace EpicInk.UI.Rendering;

/// <summary>
/// Turns annotation models into WPF drawing commands. Pens and brushes are
/// cached and frozen so repeated strokes with the same style allocate nothing
/// and render on the composition thread (hardware accelerated).
/// </summary>
public static class AnnotationRenderer
{
    private static readonly Dictionary<(string Color, double Thickness, bool Highlighter), Pen> PenCache = [];
    private static readonly Dictionary<string, SolidColorBrush> BrushCache = [];

    /// <summary>Re-renders an annotation into the given visual.</summary>
    public static void Render(DrawingVisual visual, AnnotationBase annotation)
    {
        using DrawingContext context = visual.RenderOpen();
        Draw(context, annotation, visual);
    }

    /// <summary>Clears a visual's content (used for the live-stroke visual).</summary>
    public static void Clear(DrawingVisual visual)
    {
        using DrawingContext context = visual.RenderOpen();
    }

    private static void Draw(DrawingContext context, AnnotationBase annotation, Visual visual)
    {
        switch (annotation)
        {
            case Stroke { IsShape: true } shape:
                DrawShape(context, shape);
                break;
            case Stroke stroke:
                DrawFreehand(context, stroke);
                break;
            case TextAnnotation text:
                DrawText(context, text, visual);
                break;
        }
    }

    private static void DrawFreehand(DrawingContext context, Stroke stroke)
    {
        IReadOnlyList<StrokePoint> points = stroke.Points;
        if (points.Count == 0)
        {
            return;
        }

        Pen pen = GetPen(stroke.ColorHex, stroke.Thickness, stroke.Tool == ToolType.Highlighter);
        if (points.Count == 1)
        {
            // A click without movement renders as a dot.
            var center = new Point(points[0].X, points[0].Y);
            context.DrawEllipse(pen.Brush, null, center, stroke.Thickness / 2, stroke.Thickness / 2);
            return;
        }

        context.DrawGeometry(null, pen, BuildSmoothedGeometry(points));
    }

    private static void DrawShape(DrawingContext context, Stroke shape)
    {
        if (shape.Points.Count < 2)
        {
            return;
        }

        var start = new Point(shape.Points[0].X, shape.Points[0].Y);
        var end = new Point(shape.Points[^1].X, shape.Points[^1].Y);
        Pen pen = GetPen(shape.ColorHex, shape.Thickness, highlighter: false);

        switch (shape.Tool)
        {
            case ToolType.Line:
                context.DrawLine(pen, start, end);
                break;
            case ToolType.Rectangle:
                context.DrawRectangle(null, pen, new Rect(start, end));
                break;
            case ToolType.Ellipse:
                var rect = new Rect(start, end);
                var center = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
                context.DrawEllipse(null, pen, center, rect.Width / 2, rect.Height / 2);
                break;
            case ToolType.Arrow:
                DrawArrow(context, pen, start, end);
                break;
        }
    }

    private static void DrawArrow(DrawingContext context, Pen pen, Point start, Point end)
    {
        Vector direction = end - start;
        double length = direction.Length;
        if (length < 1)
        {
            return;
        }

        direction.Normalize();
        double headLength = Math.Max(12, pen.Thickness * 3.5);
        var orthogonal = new Vector(-direction.Y, direction.X);

        // Shorten the shaft so it does not poke out of the filled head.
        Point shaftEnd = end - direction * headLength * 0.6;
        context.DrawLine(pen, start, shaftEnd);

        Point headBase = end - direction * headLength;
        Point wing1 = headBase + orthogonal * headLength * 0.45;
        Point wing2 = headBase - orthogonal * headLength * 0.45;

        var head = new StreamGeometry();
        using (StreamGeometryContext geometryContext = head.Open())
        {
            geometryContext.BeginFigure(end, isFilled: true, isClosed: true);
            geometryContext.LineTo(wing1, isStroked: false, isSmoothJoin: false);
            geometryContext.LineTo(wing2, isStroked: false, isSmoothJoin: false);
        }

        head.Freeze();
        context.DrawGeometry(pen.Brush, null, head);
    }

    private static void DrawText(DrawingContext context, TextAnnotation annotation, Visual visual)
    {
        var typeface = new Typeface(
            new FontFamily(annotation.FontFamily),
            annotation.Italic ? FontStyles.Italic : FontStyles.Normal,
            annotation.Bold ? FontWeights.Bold : FontWeights.Normal,
            FontStretches.Normal);

        double pixelsPerDip = VisualTreeHelper.GetDpi(visual).PixelsPerDip;
        var formatted = new FormattedText(
            annotation.Text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            annotation.FontSize,
            GetBrush(annotation.ColorHex),
            pixelsPerDip);

        // Report real metrics back to the model so eraser hit-testing is accurate.
        annotation.MeasuredWidth = formatted.WidthIncludingTrailingWhitespace;
        annotation.MeasuredHeight = formatted.Height;

        context.DrawText(formatted, new Point(annotation.Position.X, annotation.Position.Y));
    }

    /// <summary>
    /// Converts sampled input points into a smooth path using Catmull-Rom
    /// interpolation expressed as cubic Beziers.
    /// </summary>
    private static StreamGeometry BuildSmoothedGeometry(IReadOnlyList<StrokePoint> points)
    {
        var geometry = new StreamGeometry();
        using (StreamGeometryContext context = geometry.Open())
        {
            context.BeginFigure(new Point(points[0].X, points[0].Y), isFilled: false, isClosed: false);

            if (points.Count == 2)
            {
                context.LineTo(new Point(points[1].X, points[1].Y), isStroked: true, isSmoothJoin: true);
            }
            else
            {
                for (int i = 0; i < points.Count - 1; i++)
                {
                    StrokePoint p0 = points[Math.Max(i - 1, 0)];
                    StrokePoint p1 = points[i];
                    StrokePoint p2 = points[i + 1];
                    StrokePoint p3 = points[Math.Min(i + 2, points.Count - 1)];

                    var control1 = new Point(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6);
                    var control2 = new Point(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6);
                    context.BezierTo(control1, control2, new Point(p2.X, p2.Y), isStroked: true, isSmoothJoin: true);
                }
            }
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Returns a frozen, cached pen for the given style.</summary>
    public static Pen GetPen(string colorHex, double thickness, bool highlighter)
    {
        var key = (colorHex, thickness, highlighter);
        if (PenCache.TryGetValue(key, out Pen? pen))
        {
            return pen;
        }

        pen = new Pen(GetBrush(colorHex), thickness)
        {
            // Round caps give ink a natural look; flat caps give the highlighter
            // its marker feel.
            StartLineCap = highlighter ? PenLineCap.Flat : PenLineCap.Round,
            EndLineCap = highlighter ? PenLineCap.Flat : PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();
        PenCache[key] = pen;
        return pen;
    }

    /// <summary>Returns a frozen, cached brush for a hex color.</summary>
    public static SolidColorBrush GetBrush(string colorHex)
    {
        if (BrushCache.TryGetValue(colorHex, out SolidColorBrush? brush))
        {
            return brush;
        }

        brush = new SolidColorBrush(ParseColor(colorHex));
        brush.Freeze();
        BrushCache[colorHex] = brush;
        return brush;
    }

    /// <summary>Parses #RRGGBB / #AARRGGBB hex; falls back to red on bad input.</summary>
    public static Color ParseColor(string colorHex)
    {
        try
        {
            return (Color)ColorConverter.ConvertFromString(colorHex);
        }
        catch (FormatException)
        {
            return Colors.Red;
        }
    }
}
