using System.Text.Json;
using System.Text.Json.Serialization;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;

namespace EpicInk.Infrastructure.Settings;

/// <summary>
/// Persists <see cref="AppSettings"/> as human-readable JSON under
/// <c>%AppData%\EpicInk\settings.json</c>. Corrupt files are backed up and
/// replaced with defaults instead of crashing the app.
/// </summary>
public sealed class JsonSettingsService : ISettingsService
{
    /// <summary>Serializer options shared by load and save (indented, enums as strings).</summary>
    public static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ILogService _log;
    private readonly string _filePath;
    private readonly SemaphoreSlim _ioLock = new(1, 1);

    public JsonSettingsService(ILogService log)
        : this(log, Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EpicInk",
            "settings.json"))
    {
    }

    /// <summary>Test-friendly constructor with an explicit file location.</summary>
    public JsonSettingsService(ILogService log, string filePath)
    {
        _log = log;
        _filePath = filePath;
        Current = AppSettings.CreateDefault();
    }

    /// <inheritdoc />
    public AppSettings Current { get; private set; }

    /// <inheritdoc />
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_filePath))
            {
                _log.Info("Settings: no settings file found, using defaults.");
                return;
            }

            await using FileStream stream = File.OpenRead(_filePath);
            AppSettings? loaded = await JsonSerializer
                .DeserializeAsync<AppSettings>(stream, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);

            if (loaded is not null)
            {
                MergeDefaults(loaded);
                Current = loaded;
                _log.Info("Settings: loaded successfully.");
            }
        }
        catch (JsonException ex)
        {
            _log.Error("Settings: file is corrupt, restoring defaults.", ex);
            TryBackupCorruptFile();
            Current = AppSettings.CreateDefault();
        }
        catch (IOException ex)
        {
            _log.Error("Settings: could not read the settings file, using defaults.", ex);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

            // Write-then-rename keeps the previous file intact if the process dies mid-save.
            string tempPath = _filePath + ".tmp";
            await using (FileStream stream = File.Create(tempPath))
            {
                await JsonSerializer
                    .SerializeAsync(stream, Current, SerializerOptions, cancellationToken)
                    .ConfigureAwait(false);
            }

            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error("Settings: saving failed.", ex);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    /// <summary>
    /// Fills in collections that are empty in an older/hand-edited settings file
    /// so the UI never ends up without a palette or hotkeys.
    /// </summary>
    private static void MergeDefaults(AppSettings loaded)
    {
        AppSettings defaults = AppSettings.CreateDefault();
        if (loaded.PaletteColors.Count == 0)
        {
            loaded.PaletteColors = defaults.PaletteColors;
        }

        if (loaded.Hotkeys.Count == 0)
        {
            loaded.Hotkeys = defaults.Hotkeys;
        }
    }

    private void TryBackupCorruptFile()
    {
        try
        {
            File.Move(_filePath, _filePath + ".corrupt.bak", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warn($"Settings: could not back up corrupt file: {ex.Message}");
        }
    }
}
