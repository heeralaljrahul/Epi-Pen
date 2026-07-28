using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;
using EpicInk.UI.Services;

namespace EpicInk.UI.ViewModels;

/// <summary>A single editable hotkey binding row.</summary>
public sealed partial class HotkeyBindingItem(string actionName, string gesture) : ObservableObject
{
    public string ActionName { get; } = actionName;

    [ObservableProperty]
    private string gesture = gesture;
}

/// <summary>
/// View-model for the settings dialog. Edits a working copy and applies
/// everything (theme, startup registration, hotkeys, persistence) on save.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settings;
    private readonly IStartupService _startup;
    private readonly IThemeService _themes;
    private readonly IHotkeyService _hotkeys;
    private readonly IUndoRedoService _undoRedo;
    private readonly IDialogService _dialogs;
    private readonly ILogService _log;

    public SettingsViewModel(
        ISettingsService settings,
        IStartupService startup,
        IThemeService themes,
        IHotkeyService hotkeys,
        IUndoRedoService undoRedo,
        IDialogService dialogs,
        ILogService log)
    {
        _settings = settings;
        _startup = startup;
        _themes = themes;
        _hotkeys = hotkeys;
        _undoRedo = undoRedo;
        _dialogs = dialogs;
        _log = log;

        AppSettings current = settings.Current;
        launchOnStartup = current.LaunchOnStartup;
        theme = current.Theme;
        toolbarAutoCollapse = current.ToolbarAutoCollapse;
        confirmBeforeClear = current.ConfirmBeforeClear;
        copyScreenshotToClipboard = current.CopyScreenshotToClipboard;
        screenshotFormat = current.ScreenshotFormat;
        screenshotDirectory = current.ScreenshotDirectory ?? string.Empty;
        undoHistoryDepth = current.UndoHistoryDepth;
        highlightCursorSize = current.HighlightCursorSize;
        highlightCursorOpacity = current.HighlightCursorOpacity;

        HotkeyItems = new ObservableCollection<HotkeyBindingItem>(
            Enum.GetValues<HotkeyAction>().Select(action =>
                new HotkeyBindingItem(action.ToString(), current.GetHotkey(action) ?? string.Empty)));
    }

    /// <summary>Raised when the dialog should close; the argument reports whether changes were saved.</summary>
    public event Action<bool>? CloseRequested;

    [ObservableProperty]
    private bool launchOnStartup;

    [ObservableProperty]
    private ThemeMode theme;

    [ObservableProperty]
    private bool toolbarAutoCollapse;

    [ObservableProperty]
    private bool confirmBeforeClear;

    [ObservableProperty]
    private bool copyScreenshotToClipboard;

    [ObservableProperty]
    private ScreenshotFormat screenshotFormat;

    [ObservableProperty]
    private string screenshotDirectory = string.Empty;

    [ObservableProperty]
    private int undoHistoryDepth;

    [ObservableProperty]
    private double highlightCursorSize;

    [ObservableProperty]
    private double highlightCursorOpacity;

    public ObservableCollection<HotkeyBindingItem> HotkeyItems { get; }

    public IReadOnlyList<ThemeMode> Themes { get; } = [ThemeMode.Dark, ThemeMode.Light];

    public IReadOnlyList<ScreenshotFormat> ScreenshotFormats { get; } =
        [ScreenshotFormat.Png, ScreenshotFormat.Jpg, ScreenshotFormat.Bmp];

    [RelayCommand]
    private async Task SaveAsync()
    {
        // Validate hotkeys before committing anything.
        foreach (HotkeyBindingItem item in HotkeyItems)
        {
            if (item.Gesture.Length > 0 && !HotkeyGesture.TryParse(item.Gesture, out _))
            {
                _dialogs.ShowMessage(
                    "EpicInk",
                    $"'{item.Gesture}' is not a valid hotkey for {item.ActionName}. Use the form Ctrl+Shift+K.");
                return;
            }
        }

        AppSettings current = _settings.Current;
        current.LaunchOnStartup = LaunchOnStartup;
        current.Theme = Theme;
        current.ToolbarAutoCollapse = ToolbarAutoCollapse;
        current.ConfirmBeforeClear = ConfirmBeforeClear;
        current.CopyScreenshotToClipboard = CopyScreenshotToClipboard;
        current.ScreenshotFormat = ScreenshotFormat;
        current.ScreenshotDirectory = string.IsNullOrWhiteSpace(ScreenshotDirectory) ? null : ScreenshotDirectory;
        current.UndoHistoryDepth = Math.Max(0, UndoHistoryDepth);
        current.HighlightCursorSize = Math.Clamp(HighlightCursorSize, 16, 400);
        current.HighlightCursorOpacity = Math.Clamp(HighlightCursorOpacity, 0.05, 1.0);

        foreach (HotkeyBindingItem item in HotkeyItems)
        {
            if (Enum.TryParse(item.ActionName, out HotkeyAction action))
            {
                current.SetHotkey(action, item.Gesture);
            }
        }

        // Apply side effects.
        _themes.Apply(Theme);
        _undoRedo.MaxHistoryDepth = current.UndoHistoryDepth;
        _hotkeys.RegisterAll(current.Hotkeys);
        try
        {
            _startup.SetEnabled(LaunchOnStartup);
        }
        catch (Exception ex)
        {
            _log.Error("Settings: applying startup registration failed.", ex);
        }

        await _settings.SaveAsync();
        CloseRequested?.Invoke(true);
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(false);
}
