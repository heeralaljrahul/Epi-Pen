using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Infrastructure.Interop;

/// <summary>
/// Reads the global cursor position via <c>GetCursorPos</c>. Cheap enough to be
/// polled at 60 Hz by the highlight-cursor halo.
/// </summary>
public sealed class CursorService : ICursorService
{
    /// <inheritdoc />
    public PointD GetCursorPosition()
    {
        NativeMethods.GetCursorPos(out NativeMethods.POINT p);
        return new PointD(p.X, p.Y);
    }
}
