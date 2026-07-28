using EpicInk.Core.Interfaces;

namespace EpicInk.Infrastructure.Interop;

/// <summary>
/// Applies the extended window styles that make the overlay behave like
/// Epic Pen's: layered, click-through when idle, invisible to Alt-Tab,
/// and never stealing focus.
/// </summary>
public sealed class WindowEffectsService : IWindowEffectsService
{
    /// <inheritdoc />
    public void ApplyOverlayStyles(nint hwnd)
    {
        long style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE);
        style |= NativeMethods.WS_EX_LAYERED
               | NativeMethods.WS_EX_TOOLWINDOW
               | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, style);
    }

    /// <inheritdoc />
    public void ApplyToolbarStyles(nint hwnd)
    {
        long style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE);
        style |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, style);
    }

    /// <inheritdoc />
    public void SetClickThrough(nint hwnd, bool clickThrough) =>
        UpdateStyleFlag(hwnd, NativeMethods.WS_EX_TRANSPARENT, clickThrough);

    /// <inheritdoc />
    public void SetNoActivate(nint hwnd, bool noActivate) =>
        UpdateStyleFlag(hwnd, NativeMethods.WS_EX_NOACTIVATE, noActivate);

    private static void UpdateStyleFlag(nint hwnd, long flag, bool set)
    {
        long style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE);
        long newStyle = set ? style | flag : style & ~flag;
        if (newStyle != style)
        {
            NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, newStyle);
        }
    }
}
