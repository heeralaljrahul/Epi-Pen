namespace EpicInk.Core.Models;

/// <summary>
/// A block of text placed on the overlay with the Text tool.
/// </summary>
public sealed class TextAnnotation : AnnotationBase
{
    /// <summary>The text content.</summary>
    public required string Text { get; init; }

    /// <summary>Top-left corner of the text block in device-independent pixels.</summary>
    public required PointD Position { get; init; }

    /// <summary>Font family name; must resolve on the rendering side.</summary>
    public string FontFamily { get; init; } = "Segoe UI";

    /// <summary>Font size in device-independent pixels.</summary>
    public double FontSize { get; init; } = 24;

    public bool Bold { get; init; }

    public bool Italic { get; init; }

    /// <summary>
    /// Measured size of the rendered text, set by the renderer after layout.
    /// Falls back to an estimate until measured, which keeps hit-testing usable.
    /// </summary>
    public double MeasuredWidth { get; set; }

    /// <inheritdoc cref="MeasuredWidth"/>
    public double MeasuredHeight { get; set; }

    /// <inheritdoc />
    public override RectD GetBounds()
    {
        // A conservative estimate is used until the renderer reports real metrics.
        double width = MeasuredWidth > 0 ? MeasuredWidth : Text.Length * FontSize * 0.6;
        double height = MeasuredHeight > 0 ? MeasuredHeight : FontSize * 1.4;
        return new RectD(Position.X, Position.Y, width, height);
    }

    /// <inheritdoc />
    public override bool HitTest(in PointD point, double radius) =>
        GetBounds().Inflate(radius).Contains(point);
}
