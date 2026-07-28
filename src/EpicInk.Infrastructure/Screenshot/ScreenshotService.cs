using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using System.Windows.Forms;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Infrastructure.Screenshot;

/// <summary>
/// GDI+-based screenshot engine. Captures with <c>CaptureBlt</c> so layered
/// windows — including the EpicInk overlay with its annotations — are part of
/// the image. The bitmap is captured and put on the clipboard synchronously on
/// the calling (STA/UI) thread; encoding to disk happens on the thread pool.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class ScreenshotService(ISettingsService settings, ILogService log) : IScreenshotService
{
    private const CopyPixelOperation CaptureOperation =
        CopyPixelOperation.SourceCopy | CopyPixelOperation.CaptureBlt;

    /// <inheritdoc />
    public Task<ScreenshotResult> CaptureVirtualScreenAsync(CancellationToken cancellationToken = default)
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        return CaptureAsync(bounds, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ScreenshotResult> CaptureMonitorAtPointAsync(PointD devicePoint, CancellationToken cancellationToken = default)
    {
        var point = new System.Drawing.Point((int)devicePoint.X, (int)devicePoint.Y);
        Rectangle bounds = Screen.FromPoint(point).Bounds;
        return CaptureAsync(bounds, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ScreenshotResult> CaptureRegionAsync(RectD deviceRegion, CancellationToken cancellationToken = default)
    {
        var bounds = new Rectangle(
            (int)deviceRegion.X,
            (int)deviceRegion.Y,
            (int)deviceRegion.Width,
            (int)deviceRegion.Height);
        return CaptureAsync(bounds, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ScreenshotResult> CaptureVirtualScreenToClipboardAsync(CancellationToken cancellationToken = default)
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return Task.FromResult(ScreenshotResult.Fail("The capture region is empty."));
        }

        try
        {
            using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CaptureOperation);
            }

            Clipboard.SetImage(bitmap);
            log.Info("Screenshot: full screen copied to the clipboard.");
            return Task.FromResult(ScreenshotResult.ClipboardOnly());
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException)
        {
            log.Error("Screenshot: clipboard capture failed.", ex);
            return Task.FromResult(ScreenshotResult.Fail(ex.Message));
        }
    }

    private async Task<ScreenshotResult> CaptureAsync(Rectangle bounds, CancellationToken cancellationToken)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return ScreenshotResult.Fail("The capture region is empty.");
        }

        Bitmap? bitmap = null;
        try
        {
            bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CaptureOperation);
            }

            if (settings.Current.CopyScreenshotToClipboard)
            {
                // Clipboard access requires the STA thread we were called on.
                Clipboard.SetImage(bitmap);
            }

            string path = BuildTargetPath();
            Bitmap toSave = bitmap;
            await Task.Run(() => Save(toSave, path), cancellationToken).ConfigureAwait(false);

            log.Info($"Screenshot: saved {bounds.Width}x{bounds.Height} capture to {path}");
            return ScreenshotResult.Ok(path);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        {
            log.Error("Screenshot: capture failed.", ex);
            return ScreenshotResult.Fail(ex.Message);
        }
        finally
        {
            bitmap?.Dispose();
        }
    }

    private string BuildTargetPath()
    {
        string directory = settings.Current.ScreenshotDirectory
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "EpicInk");
        Directory.CreateDirectory(directory);

        string extension = settings.Current.ScreenshotFormat switch
        {
            ScreenshotFormat.Jpg => "jpg",
            ScreenshotFormat.Bmp => "bmp",
            _ => "png",
        };

        return Path.Combine(directory, $"EpicInk_{DateTime.Now:yyyyMMdd_HHmmss}.{extension}");
    }

    private void Save(Bitmap bitmap, string path)
    {
        switch (settings.Current.ScreenshotFormat)
        {
            case ScreenshotFormat.Jpg:
                SaveJpeg(bitmap, path, quality: 90);
                break;
            case ScreenshotFormat.Bmp:
                bitmap.Save(path, ImageFormat.Bmp);
                break;
            default:
                bitmap.Save(path, ImageFormat.Png);
                break;
        }
    }

    private static void SaveJpeg(Bitmap bitmap, string path, long quality)
    {
        ImageCodecInfo? encoder = Array.Find(
            ImageCodecInfo.GetImageEncoders(),
            c => c.FormatID == ImageFormat.Jpeg.Guid);

        if (encoder is null)
        {
            bitmap.Save(path, ImageFormat.Jpeg);
            return;
        }

        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        bitmap.Save(path, encoder, parameters);
    }
}
