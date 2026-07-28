using EpicInk.Core.Models;

namespace EpicInk.Core.Interfaces;

/// <summary>
/// System-wide hotkey registration. Implementations own any OS resources
/// (message windows, hook handles) and release them on dispose.
/// </summary>
public interface IHotkeyService : IDisposable
{
    /// <summary>Raised on the UI thread when a registered hotkey is pressed.</summary>
    event Action<HotkeyAction>? HotkeyPressed;

    /// <summary>
    /// Replaces all registrations with the given bindings (action name → gesture text).
    /// Invalid or conflicting gestures are skipped and reported via the log.
    /// </summary>
    void RegisterAll(IReadOnlyDictionary<string, string> bindings);

    /// <summary>Removes every registration.</summary>
    void UnregisterAll();
}
