namespace EpicInk.Core.Interfaces;

/// <summary>
/// Native window-style operations needed by the overlay (Win32 extended styles).
/// Abstracted behind an interface so view-models and tests never touch interop.
/// </summary>
public interface IWindowEffectsService
{
    /// <summary>
    /// Applies the base overlay styles: <c>WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE</c>
    /// (layered rendering, hidden from Alt-Tab, never steals focus).
    /// </summary>
    void ApplyOverlayStyles(nint hwnd);

    /// <summary>
    /// Applies the toolbar styles: <c>WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE</c>.
    /// Clicking toolbar buttons must never pull focus away from the application
    /// being annotated (a fullscreen game would minimize otherwise).
    /// </summary>
    void ApplyToolbarStyles(nint hwnd);

    /// <summary>Adds or removes <c>WS_EX_TRANSPARENT</c> so the window ignores or receives mouse input.</summary>
    void SetClickThrough(nint hwnd, bool clickThrough);

    /// <summary>Adds or removes <c>WS_EX_NOACTIVATE</c>; temporarily removed while editing text.</summary>
    void SetNoActivate(nint hwnd, bool noActivate);
}
