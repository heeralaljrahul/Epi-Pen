using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Core.Services;

/// <summary>
/// Default implementation of the shared tool state. Remembers a per-tool
/// thickness (Epic Pen behavior: switching tools restores the last size used
/// with that tool).
/// </summary>
public sealed class ToolStateService : IToolStateService
{
    private readonly Dictionary<ToolType, double> _thicknessByTool = new()
    {
        [ToolType.Pen] = 4,
        [ToolType.Highlighter] = 14,
        [ToolType.Line] = 4,
        [ToolType.Rectangle] = 4,
        [ToolType.Ellipse] = 4,
        [ToolType.Arrow] = 4,
    };

    private ToolType _currentTool = ToolType.Pen;
    private string _colorHex = "#FFE53935";
    private double _eraserSize = 24;
    private FadeMode _fadeMode = FadeMode.Disabled;
    private WhiteboardMode _whiteboard = WhiteboardMode.Off;
    private bool _inkVisible = true;
    private bool _highlightCursorEnabled;
    private string _textFontFamily = "Segoe UI";
    private double _textFontSize = 24;
    private bool _textBold;
    private bool _textItalic;

    /// <inheritdoc />
    public event Action<string>? StateChanged;

    /// <inheritdoc />
    public ToolType CurrentTool
    {
        get => _currentTool;
        set => SetField(ref _currentTool, value, nameof(CurrentTool));
    }

    /// <inheritdoc />
    public string ColorHex
    {
        get => _colorHex;
        set => SetField(ref _colorHex, value, nameof(ColorHex));
    }

    /// <inheritdoc />
    public double CurrentThickness
    {
        get => GetThickness(_currentTool);
        set
        {
            ToolType tool = _currentTool;
            if (!_thicknessByTool.TryGetValue(tool, out double existing) || Math.Abs(existing - value) > double.Epsilon)
            {
                _thicknessByTool[tool] = value;
                StateChanged?.Invoke(nameof(CurrentThickness));
            }
        }
    }

    /// <inheritdoc />
    public double EraserSize
    {
        get => _eraserSize;
        set => SetField(ref _eraserSize, value, nameof(EraserSize));
    }

    /// <inheritdoc />
    public FadeMode FadeMode
    {
        get => _fadeMode;
        set => SetField(ref _fadeMode, value, nameof(FadeMode));
    }

    /// <inheritdoc />
    public WhiteboardMode Whiteboard
    {
        get => _whiteboard;
        set => SetField(ref _whiteboard, value, nameof(Whiteboard));
    }

    /// <inheritdoc />
    public bool InkVisible
    {
        get => _inkVisible;
        set => SetField(ref _inkVisible, value, nameof(InkVisible));
    }

    /// <inheritdoc />
    public bool HighlightCursorEnabled
    {
        get => _highlightCursorEnabled;
        set => SetField(ref _highlightCursorEnabled, value, nameof(HighlightCursorEnabled));
    }

    /// <inheritdoc />
    public string TextFontFamily
    {
        get => _textFontFamily;
        set => SetField(ref _textFontFamily, value, nameof(TextFontFamily));
    }

    /// <inheritdoc />
    public double TextFontSize
    {
        get => _textFontSize;
        set => SetField(ref _textFontSize, value, nameof(TextFontSize));
    }

    /// <inheritdoc />
    public bool TextBold
    {
        get => _textBold;
        set => SetField(ref _textBold, value, nameof(TextBold));
    }

    /// <inheritdoc />
    public bool TextItalic
    {
        get => _textItalic;
        set => SetField(ref _textItalic, value, nameof(TextItalic));
    }

    /// <inheritdoc />
    public double GetThickness(ToolType tool) =>
        _thicknessByTool.TryGetValue(tool, out double thickness) ? thickness : 4;

    /// <summary>Seeds the state from persisted settings at startup.</summary>
    public void LoadFrom(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        // The app always starts passive (Cursor mode) so the overlay is
        // click-through until the user explicitly picks a drawing tool —
        // starting with an input-capturing tool would silently swallow every
        // click on the desktop right after launch.
        _currentTool = ToolType.Cursor;
        _colorHex = settings.LastColorHex;
        _thicknessByTool[ToolType.Pen] = settings.PenThickness;
        _thicknessByTool[ToolType.Highlighter] = settings.HighlighterThickness;
        _eraserSize = settings.EraserSize;
        _fadeMode = settings.FadeMode;
        _highlightCursorEnabled = settings.HighlightCursorEnabled;
        _textFontFamily = settings.TextFontFamily;
        _textFontSize = settings.TextFontSize;
        _textBold = settings.TextBold;
        _textItalic = settings.TextItalic;
    }

    /// <summary>Writes the state back into settings before persisting.</summary>
    public void SaveTo(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.LastTool = _currentTool;
        settings.LastColorHex = _colorHex;
        settings.PenThickness = GetThickness(ToolType.Pen);
        settings.HighlighterThickness = GetThickness(ToolType.Highlighter);
        settings.EraserSize = _eraserSize;
        settings.FadeMode = _fadeMode;
        settings.HighlightCursorEnabled = _highlightCursorEnabled;
        settings.TextFontFamily = _textFontFamily;
        settings.TextFontSize = _textFontSize;
        settings.TextBold = _textBold;
        settings.TextItalic = _textItalic;
    }

    private void SetField<T>(ref T field, T value, string propertyName)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            StateChanged?.Invoke(propertyName);
        }
    }
}
