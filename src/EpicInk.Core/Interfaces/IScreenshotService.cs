using EpicInk.Core.Models;

namespace EpicInk.Core.Interfaces;

/// <summary>Outcome of a screenshot capture.</summary>
/// <param name="Success">Whether the capture and save succeeded.</param>
/// <param name="FilePath">Full path of the saved image when successful.</param>
/// <param name="Error">Failure description when unsuccessful.</param>
public sealed record ScreenshotResult(bool Success, string? FilePath, string? Error)
{
    public static ScreenshotResult Ok(string path) => new(true, path, null);

    /// <summary>A successful clipboard-only capture (no file written).</summary>
    public static ScreenshotResult ClipboardOnly() => new(true, null, null);

    public static ScreenshotResult Fail(string error) => new(false, null, error);
}

/// <summary>
/// Captures the (annotated) screen to disk and optionally to the clipboard.
/// All coordinates are physical device pixels in virtual-screen space.
/// </summary>
public interface IScreenshotService
{
    /// <summary>Captures the entire virtual desktop across all monitors.</summary>
    Task<ScreenshotResult> CaptureVirtualScreenAsync(CancellationToken cancellationToken = default);

    /// <summary>Captures the monitor containing the given point (typically the cursor).</summary>
    Task<ScreenshotResult> CaptureMonitorAtPointAsync(PointD devicePoint, CancellationToken cancellationToken = default);

    /// <summary>Captures an arbitrary rectangular region.</summary>
    Task<ScreenshotResult> CaptureRegionAsync(RectD deviceRegion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Captures the entire virtual desktop directly to the clipboard without
    /// writing a file (the toolbar's clipboard button).
    /// </summary>
    Task<ScreenshotResult> CaptureVirtualScreenToClipboardAsync(CancellationToken cancellationToken = default);
}
