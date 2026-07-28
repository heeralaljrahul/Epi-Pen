using System.Windows;
using System.Windows.Threading;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Services;
using EpicInk.Infrastructure.Hotkeys;
using EpicInk.Infrastructure.Interop;
using EpicInk.Infrastructure.Logging;
using EpicInk.Infrastructure.Screenshot;
using EpicInk.Infrastructure.Settings;
using EpicInk.Infrastructure.Startup;
using EpicInk.Infrastructure.Tray;
using EpicInk.UI.Services;
using EpicInk.UI.ViewModels;
using EpicInk.UI.Views;
using Microsoft.Extensions.DependencyInjection;

namespace EpicInk.UI;

/// <summary>
/// Composition root: builds the service container, wires global services
/// (tray, hotkeys, crash logging) and owns application lifetime.
/// </summary>
public partial class App : Application
{
    private static int _exitRequested;

    private ServiceProvider? _services;
    private ILogService? _log;
    private Mutex? _instanceMutex;
    private int _dispatcherExceptionCount;

    /// <summary>
    /// The single exit path for every quit gesture (tray menu, toolbar menu,
    /// window close). Shutdown is deferred through the dispatcher so it never
    /// runs inside a WinForms menu message loop (which can wedge WPF's
    /// shutdown and leave a headless process alive), and a watchdog hard-kills
    /// the process if a clean shutdown hangs for any reason.
    /// </summary>
    public static void RequestExit()
    {
        if (Interlocked.Exchange(ref _exitRequested, 1) == 1)
        {
            return;
        }

        var watchdog = new Thread(() =>
        {
            Thread.Sleep(TimeSpan.FromSeconds(5));
            Environment.Exit(1);
        })
        {
            IsBackground = true,
            Name = "EpicInk.ExitWatchdog",
        };
        watchdog.Start();

        Current.Dispatcher.InvokeAsync(() => Current.Shutdown());
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // A second instance would fight the first over hotkeys and stack a
        // second invisible overlay on top — refuse to start instead.
        _instanceMutex = new Mutex(initiallyOwned: true, @"Local\EpicInk.SingleInstance", out bool isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show(
                "EpicInk is already running — look for its icon in the system tray.",
                "EpicInk",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        RegisterGlobalExceptionHandlers();

        _services = ConfigureServices();
        _log = _services.GetRequiredService<ILogService>();
        _log.Info("EpicInk starting…");

        var settings = _services.GetRequiredService<ISettingsService>();
        await settings.LoadAsync();

        // Seed runtime state from persisted settings.
        var toolState = (ToolStateService)_services.GetRequiredService<IToolStateService>();
        toolState.LoadFrom(settings.Current);

        var undoRedo = _services.GetRequiredService<IUndoRedoService>();
        undoRedo.MaxHistoryDepth = settings.Current.UndoHistoryDepth;

        _services.GetRequiredService<IThemeService>().Apply(settings.Current.Theme);

        // Windows.
        var overlay = _services.GetRequiredService<OverlayWindow>();
        var toolbar = _services.GetRequiredService<ToolbarWindow>();
        MainWindow = toolbar;
        overlay.Show();
        toolbar.Show();

        WireTray(_services);
        WireHotkeys(_services);
        WireSettingsDialog(_services);
        SyncStartupRegistration(_services);

        _log.Info("EpicInk started.");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Every step is best-effort with its own guard: one failing teardown
        // must never block the ones after it, and exit must never hang.
        try
        {
            if (_services is not null)
            {
                var settings = _services.GetRequiredService<ISettingsService>();
                var toolState = (ToolStateService)_services.GetRequiredService<IToolStateService>();
                toolState.SaveTo(settings.Current);
                if (!settings.SaveAsync().Wait(TimeSpan.FromSeconds(3)))
                {
                    _log?.Warn("Shutdown: settings save timed out and was skipped.");
                }
                else
                {
                    _log?.Info("EpicInk exiting; settings saved.");
                }
            }
        }
        catch (Exception ex)
        {
            _log?.Error("Shutdown: saving settings failed.", ex);
        }

        try
        {
            // Disposes the tray icon (removes it immediately), unregisters all
            // hotkeys and destroys their message window, and closes the log.
            _services?.Dispose();
        }
        catch (Exception)
        {
            // The log service may already be gone; nothing sensible to do.
        }

        _instanceMutex?.Dispose();
        base.OnExit(e);

        // The final guarantee the process actually dies: no stray foreground
        // thread (WinForms menus, clipboard/COM, anything third-party) may keep
        // a zombie EpicInk alive — that would also keep the built exe locked
        // and break the next Visual Studio build.
        Environment.Exit(0);
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        // Core.
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IAnnotationService, AnnotationService>();
        services.AddSingleton<IUndoRedoService, UndoRedoService>();
        services.AddSingleton<IToolStateService, ToolStateService>();
        services.AddSingleton<IFadeInkService, FadeInkService>();

        // Infrastructure.
        services.AddSingleton<ILogService, FileLogService>();
        services.AddSingleton<ISettingsService, JsonSettingsService>();
        services.AddSingleton<IHotkeyService, HotkeyManager>();
        services.AddSingleton<IStartupService, RegistryStartupService>();
        services.AddSingleton<IScreenshotService, ScreenshotService>();
        services.AddSingleton<ITrayIconService, TrayIconService>();
        services.AddSingleton<IWindowEffectsService, WindowEffectsService>();
        services.AddSingleton<ICursorService, CursorService>();

        // UI.
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IToolCursorFactory, ToolCursorFactory>();
        services.AddSingleton<OverlayViewModel>();
        services.AddSingleton<ToolbarViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddSingleton<OverlayWindow>();
        services.AddSingleton<ToolbarWindow>();
        services.AddTransient<SettingsWindow>();

        return services.BuildServiceProvider();
    }

    private void WireTray(ServiceProvider services)
    {
        var tray = services.GetRequiredService<ITrayIconService>();
        var toolbarVm = services.GetRequiredService<ToolbarViewModel>();
        var toolState = services.GetRequiredService<IToolStateService>();

        tray.ShowToolbarRequested += () =>
        {
            if (MainWindow is not null)
            {
                MainWindow.Show();
                MainWindow.Activate();
            }
        };
        tray.ToggleOverlayRequested += () => toolState.InkVisible = !toolState.InkVisible;
        tray.WhiteboardRequested += () => toolbarVm.ToggleWhiteboardCommand.Execute(null);
        tray.SettingsRequested += ShowSettingsDialog;
        tray.ExitRequested += RequestExit;
        tray.Initialize();
    }

    private void WireHotkeys(ServiceProvider services)
    {
        var hotkeys = services.GetRequiredService<IHotkeyService>();
        var toolbarVm = services.GetRequiredService<ToolbarViewModel>();
        var settings = services.GetRequiredService<ISettingsService>();

        hotkeys.HotkeyPressed += toolbarVm.HandleHotkey;
        hotkeys.RegisterAll(settings.Current.Hotkeys);
    }

    private void WireSettingsDialog(ServiceProvider services)
    {
        var toolbarVm = services.GetRequiredService<ToolbarViewModel>();
        toolbarVm.SettingsRequested += ShowSettingsDialog;
    }

    private void ShowSettingsDialog()
    {
        var window = _services!.GetRequiredService<SettingsWindow>();
        window.Owner = MainWindow;
        window.ShowDialog();
    }

    /// <summary>
    /// Keeps the registry in sync with the persisted preference (e.g. after the
    /// executable was moved).
    /// </summary>
    private void SyncStartupRegistration(ServiceProvider services)
    {
        try
        {
            var startup = services.GetRequiredService<IStartupService>();
            var settings = services.GetRequiredService<ISettingsService>();
            if (settings.Current.LaunchOnStartup != startup.IsEnabled())
            {
                startup.SetEnabled(settings.Current.LaunchOnStartup);
            }
        }
        catch (Exception ex)
        {
            _log?.Error("Startup registration sync failed.", ex);
        }
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            _log?.Error("Unhandled AppDomain exception.", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _log?.Error("Unobserved task exception.", args.Exception);
            args.SetObserved();
        };
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _log?.Error("Unhandled UI exception.", e.Exception);

        // Keep the app alive for occasional non-fatal UI errors, but a storm of
        // them means something is fundamentally broken — exit cleanly rather
        // than leave a half-dead overlay eating the user's mouse input.
        e.Handled = true;
        if (++_dispatcherExceptionCount >= 10)
        {
            _log?.Error("Too many UI exceptions; shutting down.");
            RequestExit();
        }
    }
}
