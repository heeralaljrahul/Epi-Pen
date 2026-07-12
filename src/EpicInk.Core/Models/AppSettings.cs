namespace EpicInk.Core.Models;

/// <summary>
/// All user-configurable state persisted to <c>%AppData%\EpicInk\settings.json</c>.
/// Kept as a plain mutable POCO so it serializes cleanly with System.Text.Json.
/// </summary>
public sealed class AppSettings
{
    public bool LaunchOnStartup { get; set; }

    public ThemeMode Theme { get; set; } = ThemeMode.Light;

    /// <summary>Last toolbar position (DIPs, virtual-screen coordinates); null centers on the primary monitor.</summary>
    public PointD? ToolbarPosition { get; set; }

    /// <summary>Dim the toolbar after a few seconds without interaction.</summary>
    public bool ToolbarAutoCollapse { get; set; } = true;

    public ToolType LastTool { get; set; } = ToolType.Pen;

    public string LastColorHex { get; set; } = "#FFE53935";

    public double PenThickness { get; set; } = 4;

    public double HighlighterThickness { get; set; } = 14;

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
        // 32 colors, laid out for a 4-column swatch grid (rows of related hues).
        PaletteColors =
        [
            "#FF00C853", "#FF1B5E20", "#FF00BFA5", "#FF004D40", // greens / teals
            "#FF40C4FF", "#FF2196F3", "#FF0D47A1", "#FF01579B", // blues
            "#FFFF5252", "#FFF44336", "#FFB71C1C", "#FF880E4F", // reds
            "#FFEC407A", "#FFAD1457", "#FF9C27B0", "#FF4A148C", // pinks / purples
            "#FFFFC107", "#FFFF9800", "#FFFF6D00", "#FFE65100", // ambers / oranges
            "#FFFFEB3B", "#FFF9A825", "#FFCDDC39", "#FF827717", // yellows / limes
            "#FF8D6E63", "#FF3E2723", "#FF607D8B", "#FF263238", // browns / blue-grays
            "#FFFFFFFF", "#FFBDBDBD", "#FF616161", "#FF000000", // white → black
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
