using EpicInk.Core.Models;

namespace EpicInk.Core.Interfaces;

/// <summary>
/// Provides the global cursor position (device pixels), used by the
/// highlight-cursor halo while the overlay is click-through.
/// </summary>
public interface ICursorService
{
    /// <summary>Current cursor position in physical device pixels (virtual-screen space).</summary>
    PointD GetCursorPosition();
}
