namespace EpicInk.Core.Models;

/// <summary>
/// Application commands that can be bound to a global hotkey.
/// </summary>
public enum HotkeyAction
{
    ToggleVisibility,
    SelectCursor,
    SelectPen,
    SelectHighlighter,
    SelectText,
    SelectLine,
    SelectEllipse,
    SelectRectangle,
    SelectArrow,
    SelectEraser,
    Undo,
    Redo,
    ClearScreen,
    ToggleWhiteboard,
    Screenshot,
}
