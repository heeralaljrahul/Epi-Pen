using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;
using EpicInk.UI.Rendering;
using EpicInk.UI.Services;
using EpicInk.UI.ViewModels;

namespace EpicInk.UI.Views;

/// <summary>
/// The transparent, always-on-top annotation surface covering the whole
/// virtual desktop. The code-behind contains view plumbing only: native
/// window-style application, raw input forwarding to the view-model, and
/// transient visuals (cursor halo, region rubber band, inline text editor).
/// </summary>
public partial class OverlayWindow : Window
{
    private static readonly SolidColorBrush HitTestBrush = CreateFrozenBrush(Color.FromArgb(1, 0, 0, 0));

    private readonly OverlayViewModel _viewModel;
    private readonly IWindowEffectsService _effects;
    private readonly ICursorService _cursor;
    private readonly ISettingsService _settings;
    private readonly IToolStateService _toolState;
    private readonly IToolCursorFactory _cursorFactory;
    private readonly DispatcherTimer _haloTimer;

    private nint _hwnd;
    private bool _pointerDown;
    private bool _regionDragging;
    private Point _regionStart;
    private TextBox? _textEditor;
    private Point _textEditorPosition;

    public OverlayWindow(
        OverlayViewModel viewModel,
        IWindowEffectsService effects,
        ICursorService cursor,
        ISettingsService settings,
        IToolStateService toolState,
        IToolCursorFactory cursorFactory,
        IAnnotationService annotations,
        IFadeInkService fade,
        IClock clock)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _effects = effects;
        _cursor = cursor;
        _settings = settings;
        _toolState = toolState;
        _cursorFactory = cursorFactory;
        DataContext = viewModel;

        InkCanvas.Attach(annotations, fade, clock);

        _haloTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16),
        };
        _haloTimer.Tick += OnHaloTick;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.LiveStrokeChanged += InkCanvas.UpdateLiveStroke;
        _viewModel.TextEditRequested += BeginTextEdit;

        SourceInitialized += OnSourceInitialized;
        Closed += OnClosed;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        _effects.ApplyOverlayStyles(_hwnd);
        UpdateBounds();
        ApplyInputCapture();
        ApplyWhiteboard();
        ApplyInkVisibility(animated: false);
        ApplyHighlightCursor();
        ApplyToolCursor();

        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        // SystemEvents holds static references; unsubscribing prevents a leak.
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _haloTimer.Stop();
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(UpdateBounds);

    /// <summary>Stretches the window across the entire virtual desktop (all monitors).</summary>
    private void UpdateBounds()
    {
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
    }

    // ---- Input forwarding --------------------------------------------------

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Point position = e.GetPosition(this);

        if (_viewModel.IsRegionSelectActive)
        {
            _regionDragging = true;
            _regionStart = position;
            UpdateRegionRect(position);
            RegionRect.Visibility = Visibility.Visible;
            CaptureMouse();
            return;
        }

        CommitTextEditor();
        _pointerDown = true;
        CaptureMouse();
        _viewModel.PointerDown(new PointD(position.X, position.Y), GetPressure(e));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Point position = e.GetPosition(this);

        if (_regionDragging)
        {
            UpdateRegionRect(position);
            return;
        }

        if (_pointerDown)
        {
            _viewModel.PointerMove(new PointD(position.X, position.Y), GetPressure(e));
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        Point position = e.GetPosition(this);

        if (_regionDragging)
        {
            _regionDragging = false;
            ReleaseMouseCapture();
            RegionRect.Visibility = Visibility.Collapsed;
            CompleteRegionSelect(position);
            return;
        }

        if (_pointerDown)
        {
            _pointerDown = false;
            ReleaseMouseCapture();
            _viewModel.PointerUp(new PointD(position.X, position.Y));
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_pointerDown)
        {
            _pointerDown = false;
            _viewModel.CancelGesture();
        }

        if (_regionDragging)
        {
            _regionDragging = false;
            RegionRect.Visibility = Visibility.Collapsed;
            _viewModel.CancelRegionSelect();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key != Key.Escape)
        {
            return;
        }

        if (_regionDragging || _viewModel.IsRegionSelectActive)
        {
            _regionDragging = false;
            RegionRect.Visibility = Visibility.Collapsed;
            ReleaseMouseCapture();
            _viewModel.CancelRegionSelect();
            e.Handled = true;
        }
        else if (_pointerDown)
        {
            _pointerDown = false;
            ReleaseMouseCapture();
            _viewModel.CancelGesture();
            e.Handled = true;
        }
        else if (_textEditor is not null)
        {
            CancelTextEditor();
            e.Handled = true;
        }
        else
        {
            // Nothing in progress: Escape is the panic button that hands the
            // desktop back by switching to the click-through Cursor tool.
            _viewModel.SwitchToCursor();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Pressure-ready input: stylus contacts report real pressure, mouse input
    /// reports 1. Stored per point so a pressure-sensitive brush can use it later.
    /// </summary>
    private float GetPressure(MouseEventArgs e) =>
        e.StylusDevice is { } stylus && stylus.GetStylusPoints(this) is { Count: > 0 } points
            ? points[^1].PressureFactor
            : 1f;

    // ---- Region select ------------------------------------------------------

    private void UpdateRegionRect(Point current)
    {
        double x = Math.Min(_regionStart.X, current.X);
        double y = Math.Min(_regionStart.Y, current.Y);
        Canvas.SetLeft(RegionRect, x);
        Canvas.SetTop(RegionRect, y);
        RegionRect.Width = Math.Abs(current.X - _regionStart.X);
        RegionRect.Height = Math.Abs(current.Y - _regionStart.Y);
    }

    private void CompleteRegionSelect(Point end)
    {
        var topLeft = new Point(Math.Min(_regionStart.X, end.X), Math.Min(_regionStart.Y, end.Y));
        var bottomRight = new Point(Math.Max(_regionStart.X, end.X), Math.Max(_regionStart.Y, end.Y));

        if (bottomRight.X - topLeft.X < 4 || bottomRight.Y - topLeft.Y < 4)
        {
            _viewModel.CancelRegionSelect();
            return;
        }

        // PointToScreen returns physical device pixels — exactly what GDI capture needs.
        Point deviceTopLeft = PointToScreen(topLeft);
        Point deviceBottomRight = PointToScreen(bottomRight);
        var region = new RectD(
            deviceTopLeft.X,
            deviceTopLeft.Y,
            deviceBottomRight.X - deviceTopLeft.X,
            deviceBottomRight.Y - deviceTopLeft.Y);

        _ = _viewModel.CompleteRegionSelectAsync(region);
    }

    // ---- Inline text editor -------------------------------------------------

    private void BeginTextEdit(PointD position)
    {
        CommitTextEditor();

        _textEditorPosition = new Point(position.X, position.Y);
        _textEditor = new TextBox
        {
            MinWidth = 80,
            FontFamily = new FontFamily(_toolState.TextFontFamily),
            FontSize = _toolState.TextFontSize,
            FontWeight = _toolState.TextBold ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = _toolState.TextItalic ? FontStyles.Italic : FontStyles.Normal,
            Foreground = AnnotationRenderer.GetBrush(_toolState.ColorHex),
            Background = new SolidColorBrush(Color.FromArgb(0x30, 0x80, 0x80, 0x80)),
            BorderBrush = AnnotationRenderer.GetBrush(_toolState.ColorHex),
            BorderThickness = new Thickness(1),
            AcceptsReturn = true,
            Padding = new Thickness(2),
        };

        Canvas.SetLeft(_textEditor, _textEditorPosition.X);
        Canvas.SetTop(_textEditor, _textEditorPosition.Y);
        TextEditLayer.Children.Add(_textEditor);

        _textEditor.KeyDown += OnTextEditorKeyDown;
        _textEditor.LostKeyboardFocus += OnTextEditorLostFocus;

        // The overlay normally refuses activation; allow it while typing.
        _effects.SetNoActivate(_hwnd, false);
        Activate();
        _textEditor.Focus();
    }

    private void OnTextEditorKeyDown(object sender, KeyEventArgs e)
    {
        // Enter commits, Shift+Enter inserts a line break.
        if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
        {
            CommitTextEditor();
            e.Handled = true;
        }
    }

    private void OnTextEditorLostFocus(object sender, RoutedEventArgs e) => CommitTextEditor();

    private void CommitTextEditor()
    {
        if (_textEditor is null)
        {
            return;
        }

        TextBox editor = _textEditor;
        _textEditor = null;
        editor.KeyDown -= OnTextEditorKeyDown;
        editor.LostKeyboardFocus -= OnTextEditorLostFocus;
        TextEditLayer.Children.Remove(editor);
        _effects.SetNoActivate(_hwnd, true);

        _viewModel.CommitText(editor.Text, new PointD(_textEditorPosition.X, _textEditorPosition.Y));
    }

    private void CancelTextEditor()
    {
        if (_textEditor is null)
        {
            return;
        }

        TextBox editor = _textEditor;
        _textEditor = null;
        editor.KeyDown -= OnTextEditorKeyDown;
        editor.LostKeyboardFocus -= OnTextEditorLostFocus;
        TextEditLayer.Children.Remove(editor);
        _effects.SetNoActivate(_hwnd, true);
    }

    // ---- View-model state application ---------------------------------------

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(OverlayViewModel.IsInputCaptured):
                ApplyInputCapture();
                break;
            case nameof(OverlayViewModel.Whiteboard):
                ApplyWhiteboard();
                break;
            case nameof(OverlayViewModel.InkVisible):
                ApplyInkVisibility(animated: true);
                break;
            case nameof(OverlayViewModel.HighlightCursorEnabled):
                ApplyHighlightCursor();
                break;
            case nameof(OverlayViewModel.CurrentTool):
            case nameof(OverlayViewModel.CurrentColorHex):
            case nameof(OverlayViewModel.IsRegionSelectActive):
                ApplyToolCursor();
                break;
        }
    }

    private void ApplyInputCapture()
    {
        if (_hwnd == 0)
        {
            return;
        }

        bool captured = _viewModel.IsInputCaptured;
        _effects.SetClickThrough(_hwnd, !captured);

        // A nearly transparent (alpha = 1) background keeps every pixel
        // hit-testable while remaining invisible; null restores per-pixel
        // click-through when idle.
        RootGrid.Background = captured ? HitTestBrush : null;
    }

    private void ApplyWhiteboard()
    {
        switch (_viewModel.Whiteboard)
        {
            case WhiteboardMode.White:
                BoardBackdrop.Background = Brushes.White;
                BoardBackdrop.Visibility = Visibility.Visible;
                break;
            case WhiteboardMode.Black:
                BoardBackdrop.Background = Brushes.Black;
                BoardBackdrop.Visibility = Visibility.Visible;
                break;
            default:
                BoardBackdrop.Visibility = Visibility.Collapsed;
                break;
        }
    }

    private void ApplyInkVisibility(bool animated)
    {
        double target = _viewModel.InkVisible ? 1.0 : 0.0;
        if (animated)
        {
            var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new QuadraticEase(),
            };
            InkCanvas.BeginAnimation(OpacityProperty, animation);
        }
        else
        {
            InkCanvas.Opacity = target;
        }
    }

    private void ApplyHighlightCursor()
    {
        if (_viewModel.HighlightCursorEnabled)
        {
            _haloTimer.Start();
            CursorHalo.Visibility = Visibility.Visible;
        }
        else
        {
            _haloTimer.Stop();
            CursorHalo.Visibility = Visibility.Collapsed;
        }
    }

    private void OnHaloTick(object? sender, EventArgs e)
    {
        double size = _settings.Current.HighlightCursorSize;
        CursorHalo.Width = size;
        CursorHalo.Height = size;
        CursorHalo.Opacity = _settings.Current.HighlightCursorOpacity;

        PointD device = _cursor.GetCursorPosition();
        // PointFromScreen converts physical screen pixels to this window's DIPs.
        Point local = PointFromScreen(new Point(device.X, device.Y));
        Canvas.SetLeft(CursorHalo, local.X - size / 2);
        Canvas.SetTop(CursorHalo, local.Y - size / 2);
    }

    /// <summary>The pointer becomes the active tool: pencil, marker, eraser, …</summary>
    private void ApplyToolCursor()
    {
        Cursor = _viewModel.IsRegionSelectActive
            ? Cursors.Cross
            : _cursorFactory.GetCursor(_viewModel.CurrentTool, _viewModel.CurrentColorHex);
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
