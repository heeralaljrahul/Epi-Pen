using EpicInk.Core.Models;

namespace EpicInk.Core.Interfaces;

/// <summary>
/// Owns the collection of annotations currently on screen. All mutation flows
/// through this service so the renderer can stay in sync via events.
/// Not thread-safe by design: it must only be touched from the UI thread.
/// </summary>
public interface IAnnotationService
{
    /// <summary>Annotations in z-order (oldest first).</summary>
    IReadOnlyList<AnnotationBase> Annotations { get; }

    /// <summary>Raised after an annotation is added.</summary>
    event Action<AnnotationBase>? AnnotationAdded;

    /// <summary>Raised after an annotation is removed.</summary>
    event Action<AnnotationBase>? AnnotationRemoved;

    /// <summary>Raised after all annotations were removed at once.</summary>
    event Action? Cleared;

    /// <summary>Adds an annotation on top of the existing ones.</summary>
    void Add(AnnotationBase annotation);

    /// <summary>Removes an annotation; returns <c>false</c> when it was not present.</summary>
    bool Remove(AnnotationBase annotation);

    /// <summary>Removes every annotation and raises <see cref="Cleared"/> once.</summary>
    void Clear();

    /// <summary>Returns all annotations within <paramref name="radius"/> of a point (topmost last).</summary>
    IReadOnlyList<AnnotationBase> HitTest(PointD point, double radius);
}
