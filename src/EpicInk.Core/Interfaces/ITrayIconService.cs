namespace EpicInk.Core.Interfaces;

/// <summary>
/// System tray icon with the standard EpicInk context menu. The UI layer
/// subscribes to the events and reacts; the service owns the native icon.
/// </summary>
public interface ITrayIconService : IDisposable
{
    event Action? ShowToolbarRequested;

    event Action? ToggleOverlayRequested;

    event Action? WhiteboardRequested;

    event Action? SettingsRequested;

    event Action? ExitRequested;

    /// <summary>Creates and shows the tray icon. Must be called on the UI thread.</summary>
    void Initialize();

    /// <summary>Shows a transient balloon/toast notification from the tray icon.</summary>
    void ShowNotification(string title, string message);
}
