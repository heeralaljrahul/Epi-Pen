namespace EpicInk.Core.Interfaces;

/// <summary>
/// Manages the "launch on Windows startup" registration.
/// </summary>
public interface IStartupService
{
    /// <summary>Whether the application is currently registered to start with Windows.</summary>
    bool IsEnabled();

    /// <summary>Registers or unregisters the application for startup.</summary>
    void SetEnabled(bool enabled);
}
