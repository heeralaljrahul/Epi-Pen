using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.Versioning;
using System.Windows.Forms;
using EpicInk.Core.Interfaces;
using EpicInk.Infrastructure.Interop;

namespace EpicInk.Infrastructure.Tray;

/// <summary>
/// System tray icon with the EpicInk context menu. The icon is drawn at
/// runtime (a pen nib on a colored disc) so the repository needs no binary
/// assets. Owns and disposes all GDI resources.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class TrayIconService : ITrayIconService
{
    private NotifyIcon? _notifyIcon;
    private Icon? _icon;
    private nint _iconHandle;
    private bool _disposed;

    /// <inheritdoc />
    public event Action? ShowToolbarRequested;

    /// <inheritdoc />
    public event Action? ToggleOverlayRequested;

    /// <inheritdoc />
    public event Action? WhiteboardRequested;

    /// <inheritdoc />
    public event Action? SettingsRequested;

    /// <inheritdoc />
    public event Action? ExitRequested;

    /// <inheritdoc />
    public void Initialize()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_notifyIcon is not null)
        {
            return;
        }

        _icon = CreateIcon();

        var menu = new ContextMenuStrip();
        menu.Items.Add("Show Toolbar", null, (_, _) => ShowToolbarRequested?.Invoke());
        menu.Items.Add("Hide/Show Overlay", null, (_, _) => ToggleOverlayRequested?.Invoke());
        menu.Items.Add("Whiteboard", null, (_, _) => WhiteboardRequested?.Invoke());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Settings", null, (_, _) => SettingsRequested?.Invoke());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitRequested?.Invoke());

        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = "EpicInk — screen annotation",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _notifyIcon.DoubleClick += (_, _) => ShowToolbarRequested?.Invoke();
    }

    /// <inheritdoc />
    public void ShowNotification(string title, string message)
    {
        _notifyIcon?.ShowBalloonTip(3000, title, message, ToolTipIcon.Info);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.ContextMenuStrip?.Dispose();
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        _icon?.Dispose();
        if (_iconHandle != 0)
        {
            NativeMethods.DestroyIcon(_iconHandle);
            _iconHandle = 0;
        }
    }

    private Icon CreateIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var disc = new SolidBrush(Color.FromArgb(255, 30, 136, 229));
            g.FillEllipse(disc, 1, 1, 30, 30);
            using var nib = new Pen(Color.White, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(nib, 9, 23, 21, 9);
            g.FillEllipse(Brushes.White, 7, 21, 5, 5);
        }

        // GetHicon allocates an unmanaged handle; remember it so Dispose can release it.
        _iconHandle = bitmap.GetHicon();
        return Icon.FromHandle(_iconHandle);
    }
}
