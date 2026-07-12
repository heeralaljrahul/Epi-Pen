using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Core.Services;

/// <summary>
/// In-memory annotation document. Single-threaded (UI thread) by contract.
/// </summary>
public sealed class AnnotationService : IAnnotationService
{
    private readonly List<AnnotationBase> _annotations = new(256);

    /// <inheritdoc />
    public IReadOnlyList<AnnotationBase> Annotations => _annotations;

    /// <inheritdoc />
    public event Action<AnnotationBase>? AnnotationAdded;

    /// <inheritdoc />
    public event Action<AnnotationBase>? AnnotationRemoved;

    /// <inheritdoc />
    public event Action? Cleared;

    /// <inheritdoc />
    public void Add(AnnotationBase annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        _annotations.Add(annotation);
        AnnotationAdded?.Invoke(annotation);
    }

    /// <inheritdoc />
    public bool Remove(AnnotationBase annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        if (!_annotations.Remove(annotation))
        {
            return false;
        }

        AnnotationRemoved?.Invoke(annotation);
        return true;
    }

    /// <inheritdoc />
    public void Clear()
    {
        if (_annotations.Count == 0)
        {
            return;
        }

        _annotations.Clear();
        Cleared?.Invoke();
    }

    /// <inheritdoc />
    public IReadOnlyList<AnnotationBase> HitTest(PointD point, double radius)
    {
        List<AnnotationBase>? hits = null;
        foreach (AnnotationBase annotation in _annotations)
        {
            if (annotation.HitTest(point, radius))
            {
                (hits ??= []).Add(annotation);
            }
        }

        return hits ?? (IReadOnlyList<AnnotationBase>)Array.Empty<AnnotationBase>();
    }
}
