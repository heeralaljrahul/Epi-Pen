using EpicInk.Core.Models;

namespace EpicInk.Core.Interfaces;

/// <summary>
/// Pure policy for the fading-ink feature: computes the momentary opacity of an
/// annotation from its creation time and fade duration.
/// </summary>
public interface IFadeInkService
{
    /// <summary>How long the fade-out ramp lasts once the hold period expires.</summary>
    TimeSpan FadeOutDuration { get; }

    /// <summary>
    /// The annotation's current opacity in [0, 1]. Returns the base opacity for
    /// non-fading annotations and 0 once fully faded.
    /// </summary>
    double GetOpacity(AnnotationBase annotation, DateTime utcNow);

    /// <summary>Whether the annotation has fully faded and should be removed.</summary>
    bool IsExpired(AnnotationBase annotation, DateTime utcNow);
}
