namespace EpicInk.Core.Models;

/// <summary>
/// Base class for everything that can be placed on the overlay:
/// freehand strokes, shapes and text.
/// </summary>
public abstract class AnnotationBase
{
    /// <summary>Stable identity used to correlate model objects with rendered visuals.</summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>Annotation color as #AARRGGBB or #RRGGBB hex.</summary>
    public string ColorHex { get; init; } = "#FFE53935";

    /// <summary>Base opacity in [0, 1] before any fading is applied.</summary>
    public double Opacity { get; init; } = 1.0;

    /// <summary>
    /// UTC creation time; drives the fading-ink policy. Settable because the fade
    /// countdown is restarted when a stroke is completed, not when it is begun.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// How long the annotation is held at full opacity before fading out,
    /// or <c>null</c> when it never fades.
    /// </summary>
    public TimeSpan? FadeDuration { get; init; }

    /// <summary>The bounding rectangle of the annotation, used for hit-testing and dirty-region invalidation.</summary>
    public abstract RectD GetBounds();

    /// <summary>
    /// Whether the annotation lies within <paramref name="radius"/> of the given point.
    /// Used by the stroke eraser.
    /// </summary>
    public abstract bool HitTest(in PointD point, double radius);
}
