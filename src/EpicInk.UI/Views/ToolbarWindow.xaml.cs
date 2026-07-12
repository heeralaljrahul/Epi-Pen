using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using EpicInk.Core.Interfaces;
using EpicInk.UI.ViewModels;

namespace EpicInk.UI.Views;

/// <summary>
/// The floating tool palette, styled after Epic Pen: a narrow vertical strip
/// with flat icons, flyout strips and a color block at the bottom. Code-behind
/// is limited to view concerns: dragging via the logo, position persistence,
/// auto-dimming when idle, and hiding during screen captures.
/// </summary>
public partial class ToolbarWindow : Window
{
    private readonly ToolbarViewModel _viewModel;
    private readonly ISettingsService _settings;
    private readonly DispatcherTimer _collapseTimer;

    public ToolbarWindow(ToolbarViewModel viewModel, ISettingsService settings)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _settings = settings;
        DataContext = viewModel;

        _collapseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(4),
        };
        _collapseTimer.Tick += OnCollapseTimerTick;

        _viewModel.HideForCaptureRequested += OnHideForCaptureRequested;

        Loaded += OnLoaded;
        MouseEnter += OnMouseEnterToolbar;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RestorePosition();
        RestartCollapseTimer();
    }

    /// <summary>Restores the saved position, clamped into the current virtual screen.</summary>
    private void RestorePosition()
    {
        if (_settings.Current.ToolbarPosition is { } position)
        {
            Left = Math.Clamp(
                position.X,
                SystemParameters.VirtualScreenLeft,
                SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - ActualWidth);
            Top = Math.Clamp(
                position.Y,
                SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - ActualHeight);
        }
        else
        {
            // Default: top-left of the primary monitor, like Epic Pen.
            Left = 24;
            Top = 24;
        }
    }

    /// <summary>
    /// The logo doubles as drag handle and menu button: a press that barely
    /// moves the window is a click and opens the menu.
    /// </summary>
    private void OnLogoMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        double startLeft = Left;
        double startTop = Top;

        DragMove(); // Blocks until the button is released.

        if (Math.Abs(Left - startLeft) < 3 && Math.Abs(Top - startTop) < 3)
        {
            MenuPopup.IsOpen = true;
        }
        else
        {
            _viewModel.SaveToolbarPosition(Left, Top);
        }
    }

    /// <summary>Right-clicking undo performs redo (menu also offers it).</summary>
    private void OnUndoRightClick(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel.CanRedo)
        {
            _viewModel.RedoCommand.Execute(null);
        }

        e.Handled = true;
    }

    /// <summary>Closes the popup a clicked item lives in (popups have no auto-close on click).</summary>
    private void OnPopupItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is DependencyObject item)
        {
            DependencyObject? current = item;
            while (current is not null and not Popup)
            {
                current = LogicalTreeHelper.GetParent(current);
            }

            if (current is Popup popup)
            {
                popup.IsOpen = false;
            }
        }
    }

    // ---- Auto-collapse ------------------------------------------------------

    private void OnMouseEnterToolbar(object sender, MouseEventArgs e)
    {
        RootBorder.Opacity = 1.0;
        RestartCollapseTimer();
    }

    private void OnCollapseTimerTick(object? sender, EventArgs e)
    {
        _collapseTimer.Stop();
        if (_settings.Current.ToolbarAutoCollapse && !IsMouseOver)
        {
            RootBorder.Opacity = 0.35;
        }
    }

    private void RestartCollapseTimer()
    {
        _collapseTimer.Stop();
        _collapseTimer.Start();
    }

    // ---- Screenshot support -------------------------------------------------

    private void OnHideForCaptureRequested(bool hide)
    {
        Visibility = hide ? Visibility.Hidden : Visibility.Visible;
    }
}
