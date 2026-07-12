using EpicInk.Core.Models;

namespace EpicInk.Core.Interfaces;

/// <summary>
/// The shared, observable "current tool" state: selected tool, color, sizes,
/// fade mode, whiteboard/visibility toggles and text options. Both the toolbar
/// and the overlay bind to this single source of truth.
/// </summary>
public interface IToolStateService
{
    ToolType CurrentTool { get; set; }

    /// <summary>Current ink color as #AARRGGBB hex.</summary>
    string ColorHex { get; set; }

    /// <summary>Thickness of the currently selected tool (per-tool sizes are remembered).</summary>
    double CurrentThickness { get; set; }

    double EraserSize { get; set; }

    FadeMode FadeMode { get; set; }

    WhiteboardMode Whiteboard { get; set; }

    /// <summary>Whether annotations are currently shown.</summary>
    bool InkVisible { get; set; }

    bool HighlightCursorEnabled { get; set; }

    string TextFontFamily { get; set; }

    double TextFontSize { get; set; }

    bool TextBold { get; set; }

    bool TextItalic { get; set; }

    /// <summary>Returns the remembered thickness for a specific tool.</summary>
    double GetThickness(ToolType tool);

    /// <summary>Raised after any property changes; the argument is the property name.</summary>
    event Action<string>? StateChanged;
}
