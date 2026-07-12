using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Core.Services;

/// <summary>
/// Fading-ink policy: annotations hold their base opacity for their configured
/// duration, then ramp linearly to zero over <see cref="FadeOutDuration"/>.
/// </summary>
public sealed class FadeInkService : IFadeInkService
{
    /// <inheritdoc />
    public TimeSpan FadeOutDuration { get; } = TimeSpan.FromSeconds(1.5);

    /// <inheritdoc />
    public double GetOpacity(AnnotationBase annotation, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        if (annotation.FadeDuration is not { } hold)
        {
            return annotation.Opacity;
        }

        TimeSpan age = utcNow - annotation.CreatedAtUtc;
        if (age <= hold)
        {
            return annotation.Opacity;
        }

        double fadeProgress = (age - hold) / FadeOutDuration;
        return fadeProgress >= 1
            ? 0
            : annotation.Opacity * (1 - fadeProgress);
    }

    /// <inheritdoc />
    public bool IsExpired(AnnotationBase annotation, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        return annotation.FadeDuration is { } hold
               && utcNow - annotation.CreatedAtUtc >= hold + FadeOutDuration;
    }
}
