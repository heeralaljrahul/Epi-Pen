using CommunityToolkit.Mvvm.ComponentModel;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;
using EpicInk.Core.Services.Commands;

namespace EpicInk.UI.ViewModels;

/// <summary>
/// Drives the transparent overlay: receives pointer input from the view,
/// builds strokes/shapes/text through undoable commands, and exposes the
/// state the view needs (input capture, whiteboard backdrop, region select).
/// </summary>
public sealed partial class OverlayViewModel : ObservableObject
{
    private readonly IAnnotationService _annotations;
    private readonly IUndoRedoService _undoRedo;
    private readonly IToolStateService _toolState;
    private readonly IScreenshotService _screenshots;
    private readonly IClock _clock;
    private readonly ILogService _log;

    private readonly List<AnnotationBase> _erasedThisGesture = [];
    private Stroke? _liveStroke;

    public OverlayViewModel(
        IAnnotationService annotations,
        IUndoRedoService undoRedo,
        IToolStateService toolState,
        IScreenshotService screenshots,
        IClock clock,
        ILogService log)
    {
        _annotations = annotations;
        _undoRedo = undoRedo;
        _toolState = toolState;
        _screenshots = screenshots;
        _clock = clock;
        _log = log;

        _toolState.StateChanged += OnToolStateChanged;
        RecomputeDerivedState();
    }

    /// <summary>The in-progress stroke changed; the view refreshes the live preview visual.</summary>
    public event Action<Stroke?>? LiveStrokeChanged;

    /// <summary>The user clicked with the Text tool; the view shows an inline editor.</summary>
    public event Action<PointD>? TextEditRequested;

    /// <summary>A region-select screenshot finished (successfully or not).</summary>
    public event Action<ScreenshotResult>? RegionCaptureCompleted;

    /// <summary>Whether the overlay should receive mouse input (vs. click-through).</summary>
    [ObservableProperty]
    private bool isInputCaptured;

    /// <summary>Current whiteboard backdrop.</summary>
    [ObservableProperty]
    private WhiteboardMode whiteboard;

    /// <summary>Whether annotations are visible.</summary>
    [ObservableProperty]
    private bool inkVisible = true;

    /// <summary>Whether the highlight-cursor halo is active.</summary>
    [ObservableProperty]
    private bool highlightCursorEnabled;

    /// <summary>Whether the overlay is in screenshot region-select mode.</summary>
    [ObservableProperty]
    private bool isRegionSelectActive;

    /// <summary>The currently selected tool (mirrored for the view's cursor shape).</summary>
    [ObservableProperty]
    private ToolType currentTool;

    /// <summary>The current ink color (mirrored so the view can tint the tool cursor).</summary>
    [ObservableProperty]
    private string currentColorHex = "#FFE53935";

    /// <summary>Diameter of the highlight-cursor halo in DIPs.</summary>
    public double HighlightCursorSize { get; set; } = 64;

    /// <summary>Opacity of the highlight-cursor halo.</summary>
    public double HighlightCursorOpacity { get; set; } = 0.35;

    /// <summary>Handles pointer press on the overlay (positions in DIPs).</summary>
    public void PointerDown(PointD position, float pressure = 1f)
    {
        switch (_toolState.CurrentTool)
        {
            case ToolType.Pen or ToolType.Highlighter:
                _liveStroke = CreateStroke();
                _liveStroke.AddPoint(new StrokePoint(position.X, position.Y, pressure));
                LiveStrokeChanged?.Invoke(_liveStroke);
                break;

            case ToolType.Line or ToolType.Rectangle or ToolType.Ellipse or ToolType.Arrow:
                _liveStroke = CreateStroke();
                _liveStroke.AddPoint(new StrokePoint(position.X, position.Y, pressure));
                LiveStrokeChanged?.Invoke(_liveStroke);
                break;

            case ToolType.Eraser:
                _erasedThisGesture.Clear();
                EraseAt(position);
                break;

            case ToolType.Text:
                TextEditRequested?.Invoke(position);
                break;
        }
    }

    /// <summary>Handles pointer movement while pressed.</summary>
    public void PointerMove(PointD position, float pressure = 1f)
    {
        if (_toolState.CurrentTool == ToolType.Eraser)
        {
            EraseAt(position);
            return;
        }

        if (_liveStroke is null)
        {
            return;
        }

        bool changed = _liveStroke.IsShape
            ? UpdateShapeEnd(position, pressure)
            : _liveStroke.AddPoint(new StrokePoint(position.X, position.Y, pressure));

        if (changed)
        {
            LiveStrokeChanged?.Invoke(_liveStroke);
        }
    }

    /// <summary>Handles pointer release: commits the gesture as an undoable command.</summary>
    public void PointerUp(PointD position)
    {
        if (_toolState.CurrentTool == ToolType.Eraser)
        {
            CommitErase();
            return;
        }

        if (_liveStroke is null)
        {
            return;
        }

        Stroke stroke = _liveStroke;
        _liveStroke = null;
        LiveStrokeChanged?.Invoke(null);

        if (stroke.IsShape)
        {
            stroke.SetShapeEndPoint(new StrokePoint(position.X, position.Y));
            if (stroke.Points.Count < 2 || stroke.Points[0].Position.DistanceTo(position) < 2)
            {
                return; // Degenerate shape (a click); nothing to commit.
            }
        }
        else
        {
            stroke.AddPoint(new StrokePoint(position.X, position.Y));
        }

        // The fade countdown starts when the stroke is finished, not begun.
        stroke.CreatedAtUtc = _clock.UtcNow;
        _undoRedo.Execute(new AddAnnotationCommand(_annotations, stroke));
    }

    /// <summary>Aborts the in-progress gesture (Escape, focus loss).</summary>
    public void CancelGesture()
    {
        _liveStroke = null;
        LiveStrokeChanged?.Invoke(null);
        CommitErase();
    }

    /// <summary>
    /// Escape hatch: returns to the click-through Cursor tool so the user can
    /// always get their desktop back.
    /// </summary>
    public void SwitchToCursor() => _toolState.CurrentTool = ToolType.Cursor;

    /// <summary>Commits text entered through the inline editor.</summary>
    public void CommitText(string text, PointD position)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var annotation = new TextAnnotation
        {
            Text = text,
            Position = position,
            ColorHex = _toolState.ColorHex,
            FontFamily = _toolState.TextFontFamily,
            FontSize = _toolState.TextFontSize,
            Bold = _toolState.TextBold,
            Italic = _toolState.TextItalic,
            CreatedAtUtc = _clock.UtcNow,
            FadeDuration = _toolState.FadeMode.GetHoldDuration(),
        };

        _undoRedo.Execute(new AddAnnotationCommand(_annotations, annotation));
    }

    /// <summary>Enters screenshot region-select mode.</summary>
    public void BeginRegionSelect()
    {
        IsRegionSelectActive = true;
        RecomputeDerivedState();
    }

    /// <summary>Cancels region-select mode without capturing.</summary>
    public void CancelRegionSelect()
    {
        IsRegionSelectActive = false;
        RecomputeDerivedState();
        RegionCaptureCompleted?.Invoke(ScreenshotResult.Fail("Cancelled"));
    }

    /// <summary>Captures the selected region (device pixels) and leaves region-select mode.</summary>
    public async Task CompleteRegionSelectAsync(RectD deviceRegion)
    {
        IsRegionSelectActive = false;
        RecomputeDerivedState();

        // Give the compositor a frame to hide the rubber-band rectangle.
        await Task.Delay(120);
        ScreenshotResult result = await _screenshots.CaptureRegionAsync(deviceRegion);
        RegionCaptureCompleted?.Invoke(result);
    }

    private bool UpdateShapeEnd(PointD position, float pressure)
    {
        _liveStroke!.SetShapeEndPoint(new StrokePoint(position.X, position.Y, pressure));
        return true;
    }

    private Stroke CreateStroke()
    {
        ToolType tool = _toolState.CurrentTool;
        return new Stroke
        {
            Tool = tool,
            ColorHex = _toolState.ColorHex,
            Thickness = _toolState.CurrentThickness,
            Opacity = tool == ToolType.Highlighter ? 0.45 : 1.0,
            CreatedAtUtc = _clock.UtcNow,
            FadeDuration = _toolState.FadeMode.GetHoldDuration(),
        };
    }

    private void EraseAt(PointD position)
    {
        IReadOnlyList<AnnotationBase> hits = _annotations.HitTest(position, _toolState.EraserSize / 2);
        foreach (AnnotationBase hit in hits)
        {
            // Removed immediately for visual feedback; the whole gesture becomes
            // one undoable command on pointer-up (see CommitErase).
            if (_annotations.Remove(hit))
            {
                _erasedThisGesture.Add(hit);
            }
        }
    }

    private void CommitErase()
    {
        if (_erasedThisGesture.Count == 0)
        {
            return;
        }

        // Execute() re-removes already-removed annotations, which is a harmless
        // no-op — it exists so redo works after an undo.
        _undoRedo.Execute(new RemoveAnnotationsCommand(_annotations, [.. _erasedThisGesture]));
        _erasedThisGesture.Clear();
        _log.Info("Eraser gesture committed.");
    }

    private void OnToolStateChanged(string _) => RecomputeDerivedState();

    private void RecomputeDerivedState()
    {
        CurrentTool = _toolState.CurrentTool;
        CurrentColorHex = _toolState.ColorHex;
        Whiteboard = _toolState.Whiteboard;
        InkVisible = _toolState.InkVisible;
        HighlightCursorEnabled = _toolState.HighlightCursorEnabled;
        IsInputCaptured = IsRegionSelectActive
                          || _toolState.Whiteboard != WhiteboardMode.Off
                          || _toolState.CurrentTool != ToolType.Cursor;
    }
}
