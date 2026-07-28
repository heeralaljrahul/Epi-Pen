using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;
using EpicInk.UI.Rendering;

namespace EpicInk.UI.Controls;

/// <summary>
/// Renders the annotation document using the WPF visual layer: one
/// <see cref="DrawingVisual"/> per annotation plus a reusable live-stroke
/// visual. Adding a stroke re-renders only its own visual (dirty-region
/// invalidation is handled by the composition engine), and idle cost is zero —
/// the fade timer only runs while fading ink exists.
/// </summary>
public sealed class AnnotationCanvas : FrameworkElement
{
    private readonly VisualCollection _visuals;
    private readonly DrawingVisual _liveVisual = new();
    private readonly Dictionary<Guid, (AnnotationBase Annotation, DrawingVisual Visual)> _entries = [];
    private readonly List<AnnotationBase> _expiredScratch = [];
    private readonly DispatcherTimer _fadeTimer;

    private IAnnotationService? _annotations;
    private IFadeInkService? _fade;
    private IClock? _clock;
    private int _fadingCount;

    public AnnotationCanvas()
    {
        _visuals = new VisualCollection(this) { _liveVisual };
        _fadeTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(100),
        };
        _fadeTimer.Tick += OnFadeTick;
        IsHitTestVisible = false; // Input is handled by the overlay window itself.
    }

    /// <summary>Connects the canvas to the annotation document. Call once at startup.</summary>
    public void Attach(IAnnotationService annotations, IFadeInkService fade, IClock clock)
    {
        _annotations = annotations;
        _fade = fade;
        _clock = clock;

        annotations.AnnotationAdded += OnAnnotationAdded;
        annotations.AnnotationRemoved += OnAnnotationRemoved;
        annotations.Cleared += OnCleared;

        foreach (AnnotationBase annotation in annotations.Annotations)
        {
            OnAnnotationAdded(annotation);
        }
    }

    /// <summary>Redraws the in-progress stroke; pass <c>null</c> to clear the preview.</summary>
    public void UpdateLiveStroke(Stroke? stroke)
    {
        if (stroke is null)
        {
            AnnotationRenderer.Clear(_liveVisual);
        }
        else
        {
            _liveVisual.Opacity = stroke.Opacity;
            AnnotationRenderer.Render(_liveVisual, stroke);
        }
    }

    protected override int VisualChildrenCount => _visuals.Count;

    protected override Visual GetVisualChild(int index) => _visuals[index];

    private void OnAnnotationAdded(AnnotationBase annotation)
    {
        if (_entries.ContainsKey(annotation.Id))
        {
            return;
        }

        var visual = new DrawingVisual { Opacity = annotation.Opacity };
        AnnotationRenderer.Render(visual, annotation);

        // Keep the live visual on top by inserting beneath it.
        _visuals.Insert(_visuals.Count - 1, visual);
        _entries[annotation.Id] = (annotation, visual);

        if (annotation.FadeDuration is not null)
        {
            _fadingCount++;
            _fadeTimer.IsEnabled = true;
        }
    }

    private void OnAnnotationRemoved(AnnotationBase annotation)
    {
        if (!_entries.Remove(annotation.Id, out (AnnotationBase Annotation, DrawingVisual Visual) entry))
        {
            return;
        }

        _visuals.Remove(entry.Visual);
        if (annotation.FadeDuration is not null && --_fadingCount == 0)
        {
            _fadeTimer.IsEnabled = false;
        }
    }

    private void OnCleared()
    {
        _visuals.Clear();
        _visuals.Add(_liveVisual);
        _entries.Clear();
        _fadingCount = 0;
        _fadeTimer.IsEnabled = false;
    }

    private void OnFadeTick(object? sender, EventArgs e)
    {
        if (_annotations is null || _fade is null || _clock is null)
        {
            return;
        }

        DateTime now = _clock.UtcNow;
        _expiredScratch.Clear();

        foreach ((AnnotationBase annotation, DrawingVisual visual) in _entries.Values)
        {
            if (annotation.FadeDuration is null)
            {
                continue;
            }

            if (_fade.IsExpired(annotation, now))
            {
                _expiredScratch.Add(annotation);
            }
            else
            {
                visual.Opacity = _fade.GetOpacity(annotation, now);
            }
        }

        // Expired ink is dropped outside the undo history by design: undoing
        // should never resurrect ink the user watched dissolve.
        foreach (AnnotationBase annotation in _expiredScratch)
        {
            _annotations.Remove(annotation);
        }
    }
}
