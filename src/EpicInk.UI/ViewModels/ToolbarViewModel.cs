using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;
using EpicInk.Core.Services.Commands;
using EpicInk.UI.Services;

namespace EpicInk.UI.ViewModels;

/// <summary>
/// View-model of the floating toolbar: tool selection, colors, sizes, fade
/// mode, undo/redo, clear, whiteboard, screenshots and the settings entry point.
/// </summary>
public sealed partial class ToolbarViewModel : ObservableObject
{
    private readonly IToolStateService _toolState;
    private readonly IAnnotationService _annotations;
    private readonly IUndoRedoService _undoRedo;
    private readonly ISettingsService _settings;
    private readonly IScreenshotService _screenshots;
    private readonly ICursorService _cursor;
    private readonly IDialogService _dialogs;
    private readonly ITrayIconService _tray;
    private readonly ILogService _log;
    private readonly OverlayViewModel _overlay;

    private bool _syncingFromToolState;

    public ToolbarViewModel(
        IToolStateService toolState,
        IAnnotationService annotations,
        IUndoRedoService undoRedo,
        ISettingsService settings,
        IScreenshotService screenshots,
        ICursorService cursor,
        IDialogService dialogs,
        ITrayIconService tray,
        ILogService log,
        OverlayViewModel overlay)
    {
        _toolState = toolState;
        _annotations = annotations;
        _undoRedo = undoRedo;
        _settings = settings;
        _screenshots = screenshots;
        _cursor = cursor;
        _dialogs = dialogs;
        _tray = tray;
        _log = log;
        _overlay = overlay;

        PaletteColors = new ObservableCollection<string>(settings.Current.PaletteColors);
        RecentColors = new ObservableCollection<string>(settings.Current.RecentColors);

        _toolState.StateChanged += OnToolStateChanged;
        _undoRedo.StateChanged += OnHistoryChanged;
        _overlay.RegionCaptureCompleted += OnRegionCaptureCompleted;

        SyncFromToolState();
    }

    /// <summary>Asks the view to hide (true) or restore (false) itself during a capture.</summary>
    public event Action<bool>? HideForCaptureRequested;

    /// <summary>Asks the application shell to open the settings dialog.</summary>
    public event Action? SettingsRequested;

    [ObservableProperty]
    private ToolType selectedTool;

    [ObservableProperty]
    private string selectedColorHex = "#FFE53935";

    [ObservableProperty]
    private double selectedThickness = 4;

    [ObservableProperty]
    private bool inkVisible = true;

    [ObservableProperty]
    private bool highlightCursorEnabled;

    [ObservableProperty]
    private FadeMode fadeMode;

    [ObservableProperty]
    private WhiteboardMode whiteboardMode;

    [ObservableProperty]
    private string customHexInput = string.Empty;

    [ObservableProperty]
    private double textFontSize = 24;

    [ObservableProperty]
    private bool textBold;

    [ObservableProperty]
    private bool textItalic;

    [ObservableProperty]
    private string textFontFamilyName = "Segoe UI";

    /// <summary>Preset palette swatches.</summary>
    public ObservableCollection<string> PaletteColors { get; }

    /// <summary>Recently applied custom colors, newest first.</summary>
    public ObservableCollection<string> RecentColors { get; }

    public bool CanUndo => _undoRedo.CanUndo;

    public bool CanRedo => _undoRedo.CanRedo;

    /// <summary>Whether the Text tool is active (shows the font options row).</summary>
    public bool IsTextToolSelected => SelectedTool == ToolType.Text;

    /// <summary>Whether any tool hosted in the shapes flyout is active (highlights its button).</summary>
    public bool IsShapeOrTextToolSelected => SelectedTool
        is ToolType.Text or ToolType.Line or ToolType.Rectangle or ToolType.Ellipse or ToolType.Arrow;

    [RelayCommand]
    private void SelectTool(ToolType tool) => SelectedTool = tool;

    [RelayCommand]
    private void ToggleVisibility() => InkVisible = !InkVisible;

    [RelayCommand]
    private void ToggleHighlightCursor() => HighlightCursorEnabled = !HighlightCursorEnabled;

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo() => _undoRedo.Undo();

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo() => _undoRedo.Redo();

    /// <summary>Clears all annotations on every monitor (with optional confirmation).</summary>
    [RelayCommand]
    private void ClearScreen()
    {
        if (_annotations.Annotations.Count == 0)
        {
            return;
        }

        if (_settings.Current.ConfirmBeforeClear
            && !_dialogs.Confirm("EpicInk", "Clear all annotations on screen?"))
        {
            return;
        }

        _undoRedo.Execute(new ClearAnnotationsCommand(_annotations));
    }

    /// <summary>Cycles the board backdrop: Off → White → Black → Off.</summary>
    [RelayCommand]
    private void ToggleWhiteboard()
    {
        WhiteboardMode = WhiteboardMode switch
        {
            WhiteboardMode.Off => WhiteboardMode.White,
            WhiteboardMode.White => WhiteboardMode.Black,
            _ => WhiteboardMode.Off,
        };
    }

    [RelayCommand]
    private void SelectColor(string colorHex) => SelectedColorHex = colorHex;

    /// <summary>Applies the hex color typed into the custom color box.</summary>
    [RelayCommand]
    private void ApplyCustomHex()
    {
        string input = CustomHexInput.Trim();
        if (input.Length == 0)
        {
            return;
        }

        if (!input.StartsWith('#'))
        {
            input = "#" + input;
        }

        if (input.Length is not (7 or 9)
            || !ulong.TryParse(input.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out _))
        {
            _dialogs.ShowMessage("EpicInk", "Enter a color as #RRGGBB or #AARRGGBB.");
            return;
        }

        if (input.Length == 7)
        {
            input = "#FF" + input[1..]; // Normalize to #AARRGGBB.
        }

        SelectedColorHex = input.ToUpperInvariant();
        AddRecentColor(SelectedColorHex);
        CustomHexInput = string.Empty;
    }

    [RelayCommand]
    private Task CaptureFullScreenAsync() =>
        RunCaptureAsync(() => _screenshots.CaptureVirtualScreenAsync());

    [RelayCommand]
    private Task CaptureActiveMonitorAsync() =>
        RunCaptureAsync(() => _screenshots.CaptureMonitorAtPointAsync(_cursor.GetCursorPosition()));

    /// <summary>The clipboard toolbar button: full-screen capture straight to the clipboard.</summary>
    [RelayCommand]
    private Task CaptureToClipboardAsync() =>
        RunCaptureAsync(() => _screenshots.CaptureVirtualScreenToClipboardAsync());

    /// <summary>Starts interactive region capture on the overlay.</summary>
    [RelayCommand]
    private void CaptureRegion()
    {
        HideForCaptureRequested?.Invoke(true);
        _overlay.BeginRegionSelect();
    }

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

    [RelayCommand]
    private void Exit() => Application.Current.Shutdown();

    /// <summary>Persists the toolbar position after the user finished dragging it.</summary>
    public void SaveToolbarPosition(double left, double top)
    {
        _settings.Current.ToolbarPosition = new PointD(left, top);
        _ = SaveSettingsSafeAsync();
    }

    /// <summary>Called from global hotkeys; also used by the tray menu.</summary>
    public void HandleHotkey(HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.ToggleVisibility: ToggleVisibility(); break;
            case HotkeyAction.SelectCursor: SelectedTool = ToolType.Cursor; break;
            case HotkeyAction.SelectPen: SelectedTool = ToolType.Pen; break;
            case HotkeyAction.SelectHighlighter: SelectedTool = ToolType.Highlighter; break;
            case HotkeyAction.SelectText: SelectedTool = ToolType.Text; break;
            case HotkeyAction.SelectLine: SelectedTool = ToolType.Line; break;
            case HotkeyAction.SelectEllipse: SelectedTool = ToolType.Ellipse; break;
            case HotkeyAction.SelectRectangle: SelectedTool = ToolType.Rectangle; break;
            case HotkeyAction.SelectArrow: SelectedTool = ToolType.Arrow; break;
            case HotkeyAction.SelectEraser: SelectedTool = ToolType.Eraser; break;
            case HotkeyAction.Undo: if (CanUndo) Undo(); break;
            case HotkeyAction.Redo: if (CanRedo) Redo(); break;
            case HotkeyAction.ClearScreen: ClearScreen(); break;
            case HotkeyAction.ToggleWhiteboard: ToggleWhiteboard(); break;
            case HotkeyAction.Screenshot: _ = CaptureFullScreenAsync(); break;
        }
    }

    private async Task RunCaptureAsync(Func<Task<ScreenshotResult>> capture)
    {
        HideForCaptureRequested?.Invoke(true);
        try
        {
            // Give the compositor time to actually hide the toolbar.
            await Task.Delay(250);
            ScreenshotResult result = await capture();
            NotifyCaptureResult(result);
        }
        finally
        {
            HideForCaptureRequested?.Invoke(false);
        }
    }

    private void OnRegionCaptureCompleted(ScreenshotResult result)
    {
        HideForCaptureRequested?.Invoke(false);
        if (result.Error != "Cancelled")
        {
            NotifyCaptureResult(result);
        }
    }

    private void NotifyCaptureResult(ScreenshotResult result)
    {
        if (result.Success)
        {
            _tray.ShowNotification(
                result.FilePath is null ? "Screenshot copied" : "Screenshot saved",
                result.FilePath ?? "The capture is on the clipboard.");
        }
        else
        {
            _tray.ShowNotification("Screenshot failed", result.Error ?? "Unknown error");
        }
    }

    private void AddRecentColor(string colorHex)
    {
        RecentColors.Remove(colorHex);
        RecentColors.Insert(0, colorHex);
        while (RecentColors.Count > 8)
        {
            RecentColors.RemoveAt(RecentColors.Count - 1);
        }

        _settings.Current.RecentColors = [.. RecentColors];
        _ = SaveSettingsSafeAsync();
    }

    private async Task SaveSettingsSafeAsync()
    {
        try
        {
            await _settings.SaveAsync();
        }
        catch (Exception ex)
        {
            _log.Error("Toolbar: background settings save failed.", ex);
        }
    }

    private void OnHistoryChanged()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    // ---- Two-way sync with the shared tool state --------------------------

    partial void OnSelectedToolChanged(ToolType value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.CurrentTool = value;
        }

        // Restore the size remembered for this tool.
        SelectedThickness = _toolState.GetThickness(value);

        OnPropertyChanged(nameof(IsTextToolSelected));
        OnPropertyChanged(nameof(IsShapeOrTextToolSelected));
    }

    partial void OnSelectedColorHexChanged(string value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.ColorHex = value;
        }
    }

    partial void OnSelectedThicknessChanged(double value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.CurrentThickness = value;
        }
    }

    partial void OnInkVisibleChanged(bool value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.InkVisible = value;
        }
    }

    partial void OnHighlightCursorEnabledChanged(bool value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.HighlightCursorEnabled = value;
        }
    }

    partial void OnFadeModeChanged(FadeMode value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.FadeMode = value;
        }
    }

    partial void OnWhiteboardModeChanged(WhiteboardMode value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.Whiteboard = value;
        }
    }

    partial void OnTextFontSizeChanged(double value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.TextFontSize = value;
        }
    }

    partial void OnTextBoldChanged(bool value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.TextBold = value;
        }
    }

    partial void OnTextItalicChanged(bool value)
    {
        if (!_syncingFromToolState)
        {
            _toolState.TextItalic = value;
        }
    }

    partial void OnTextFontFamilyNameChanged(string value)
    {
        if (!_syncingFromToolState && !string.IsNullOrWhiteSpace(value))
        {
            _toolState.TextFontFamily = value;
        }
    }

    private void OnToolStateChanged(string _) => SyncFromToolState();

    private void SyncFromToolState()
    {
        _syncingFromToolState = true;
        try
        {
            SelectedTool = _toolState.CurrentTool;
            SelectedColorHex = _toolState.ColorHex;
            SelectedThickness = _toolState.CurrentThickness;
            InkVisible = _toolState.InkVisible;
            HighlightCursorEnabled = _toolState.HighlightCursorEnabled;
            FadeMode = _toolState.FadeMode;
            WhiteboardMode = _toolState.Whiteboard;
            TextFontSize = _toolState.TextFontSize;
            TextBold = _toolState.TextBold;
            TextItalic = _toolState.TextItalic;
            TextFontFamilyName = _toolState.TextFontFamily;
        }
        finally
        {
            _syncingFromToolState = false;
        }
    }
}
