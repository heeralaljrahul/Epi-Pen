namespace EpicInk.Core.Models;

/// <summary>
/// All user-configurable state persisted to <c>%AppData%\EpicInk\settings.json</c>.
/// Kept as a plain mutable POCO so it serializes cleanly with System.Text.Json.
/// </summary>
public sealed class AppSettings
{
    public bool LaunchOnStartup { get; set; }

    public ThemeMode Theme { get; set; } = ThemeMode.Dark;

    /// <summary>Last toolbar position (DIPs, virtual-screen coordinates); null centers on the primary monitor.</summary>
    public PointD? ToolbarPosition { get; set; }

    /// <summary>Dim the toolbar after a few seconds without interaction.</summary>
    public bool ToolbarAutoCollapse { get; set; } = true;

    public ToolType LastTool { get; set; } = ToolType.Pen;

    public string LastColorHex { get; set; } = "#FFE53935";

    public double PenThickness { get; set; } = 4;

    public double HighlighterThickness { get; set; } = 16;

    public double EraserSize { get; set; } = 24;

    public FadeMode FadeMode { get; set; } = FadeMode.Disabled;

    public string TextFontFamily { get; set; } = "Segoe UI";

    public double TextFontSize { get; set; } = 24;

    public bool TextBold { get; set; }

    public bool TextItalic { get; set; }

    public bool HighlightCursorEnabled { get; set; }

    /// <summary>Diameter of the highlight-cursor halo in DIPs.</summary>
    public double HighlightCursorSize { get; set; } = 64;

    /// <summary>Opacity of the highlight-cursor halo in [0, 1].</summary>
    public double HighlightCursorOpacity { get; set; } = 0.35;

    public ScreenshotFormat ScreenshotFormat { get; set; } = ScreenshotFormat.Png;

    /// <summary>Directory screenshots are written to; null uses <c>Pictures\EpicInk</c>.</summary>
    public string? ScreenshotDirectory { get; set; }

    public bool CopyScreenshotToClipboard { get; set; } = true;

    public bool ConfirmBeforeClear { get; set; } = true;

    /// <summary>Maximum undo history depth; 0 means unlimited.</summary>
    public int UndoHistoryDepth { get; set; } = 200;

    /// <summary>Preset palette shown in the color picker (hex strings).</summary>
    public List<string> PaletteColors { get; set; } = [];

    /// <summary>Most recently used custom colors, newest first.</summary>
    public List<string> RecentColors { get; set; } = [];

    /// <summary>User-favorited colors.</summary>
    public List<string> FavoriteColors { get; set; } = [];

    /// <summary>
    /// Hotkey bindings keyed by <see cref="HotkeyAction"/> name. String keys keep the
    /// JSON stable and human-editable.
    /// </summary>
    public Dictionary<string, string> Hotkeys { get; set; } = [];

    /// <summary>Returns the configured gesture text for an action, or null when unbound.</summary>
    public string? GetHotkey(HotkeyAction action) =>
        Hotkeys.TryGetValue(action.ToString(), out string? gesture) ? gesture : null;

    /// <summary>Sets or clears the gesture for an action.</summary>
    public void SetHotkey(HotkeyAction action, string? gesture)
    {
        if (string.IsNullOrWhiteSpace(gesture))
        {
            Hotkeys.Remove(action.ToString());
        }
        else
        {
            Hotkeys[action.ToString()] = gesture;
        }
    }

    /// <summary>Creates settings pre-populated with the documented defaults.</summary>
    public static AppSettings CreateDefault() => new()
    {
        PaletteColors =
        [
            "#FF000000", // Black
            "#FFFFFFFF", // White
            "#FFE53935", // Red
            "#FF1E88E5", // Blue
            "#FF43A047", // Green
            "#FFFDD835", // Yellow
            "#FFFB8C00", // Orange
            "#FF8E24AA", // Purple
            "#FFEC407A", // Pink
            "#FF6D4C41", // Brown
            "#FF00ACC1", // Cyan
            "#FF7CB342", // Light green
            "#FFFFB300", // Amber
            "#FF5E35B1", // Deep purple
            "#FF90A4AE", // Blue grey
            "#FF757575", // Grey
        ],
        Hotkeys = new Dictionary<string, string>
        {
            [nameof(HotkeyAction.ToggleVisibility)] = "Ctrl+Shift+1",
            [nameof(HotkeyAction.SelectCursor)] = "Ctrl+Shift+2",
            [nameof(HotkeyAction.SelectPen)] = "Ctrl+Shift+3",
            [nameof(HotkeyAction.SelectHighlighter)] = "Ctrl+Shift+4",
            [nameof(HotkeyAction.SelectText)] = "Ctrl+Shift+5",
            [nameof(HotkeyAction.SelectLine)] = "Ctrl+Shift+L",
            [nameof(HotkeyAction.SelectEllipse)] = "Ctrl+Shift+C",
            [nameof(HotkeyAction.SelectRectangle)] = "Ctrl+Shift+R",
            [nameof(HotkeyAction.SelectArrow)] = "Ctrl+Shift+A",
            [nameof(HotkeyAction.SelectEraser)] = "Ctrl+Shift+E",
            [nameof(HotkeyAction.Undo)] = "Ctrl+Shift+6",
            [nameof(HotkeyAction.Redo)] = "Ctrl+Shift+Y",
            [nameof(HotkeyAction.ClearScreen)] = "Ctrl+Shift+7",
            [nameof(HotkeyAction.ToggleWhiteboard)] = "Ctrl+Shift+W",
            [nameof(HotkeyAction.Screenshot)] = "Ctrl+Shift+S",
        },
    };
}
