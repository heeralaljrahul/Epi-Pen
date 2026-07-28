using EpicInk.Core.Models;

namespace EpicInk.Core.Interfaces;

/// <summary>
/// Loads and persists <see cref="AppSettings"/>.
/// </summary>
public interface ISettingsService
{
    /// <summary>The live settings instance shared across the application.</summary>
    AppSettings Current { get; }

    /// <summary>Loads settings from disk, falling back to defaults on first run or corruption.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Persists the current settings to disk.</summary>
    Task SaveAsync(CancellationToken cancellationToken = default);
}
