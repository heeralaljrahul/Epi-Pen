# EpicInk

A lightweight, high-performance screen annotation tool for Windows 10/11, inspired by
[Epic Pen](https://epic-pen.com/). Draw, highlight and annotate directly on top of the
desktop, browsers, PDFs, presentations, videos, games — anything on screen — with a
transparent, click-through overlay and a floating toolbar.

Built with **C# / .NET 8 / WPF**, strict **MVVM**, dependency injection and a clean,
testable architecture. For personal use.

Multi-monitor · Global hotkeys · System tray · Auto-start · Dark & light themes

---

## Features

- **Transparent overlay** across the entire virtual desktop (all monitors), always on
  top, never steals focus, fully click-through while the Cursor tool is active. The
  app always starts in Cursor mode, and Escape switches back to it at any time, so
  the desktop is never accidentally blocked.
- **Focus-safe toolbar**: the toolbar never activates (`WS_EX_NOACTIVATE`), so
  clicking its buttons doesn't yank focus away from a fullscreen game or video.
- **Tool-shaped cursors**: over the overlay the mouse pointer becomes the active
  tool — a pencil or marker tinted with the current ink color, or an eraser.
- **Tools**: pen, highlighter, text, line, rectangle, circle/ellipse, arrow,
  stroke eraser.
- **Fading ink**: strokes can dissolve after 5 / 15 / 30 / 60 seconds.
- **Highlight cursor**: a soft halo that follows the mouse — even while the overlay is
  click-through.
- **Whiteboard / blackboard** full-screen backdrops.
- **Screenshots**: full virtual screen, current monitor, or an interactively selected
  region — saved as PNG/JPG/BMP and optionally copied to the clipboard. Annotations are
  included in the capture.
- **Undo / redo** with a command-pattern history (configurable depth). The toolbar's
  undo button performs redo on right-click.
- **Floating toolbar** styled after Epic Pen: a narrow white strip of flat vector
  icons with a red selection highlight, horizontal flyout strips (fade durations as
  stopwatch fills, pen sizes as dots, board modes, capture choices), quick CMYK
  swatches plus a 32-color palette with custom hex input, draggable via the logo
  (click the logo for the menu), remembers its position, dims when idle. Light theme
  by default; a dark variant is available in Settings.
- **Global hotkeys**, fully configurable in Settings.
- **System tray** icon with quick actions. Closing the toolbar exits the whole app
  (overlay included) — no orphaned overlay is ever left behind — and a second
  instance refuses to start while one is already running.
- **Launch on startup** via `HKCU\...\Run` (no elevation needed).
- **Pressure-ready** input pipeline: stylus pressure is recorded per point.

## Requirements

- Windows 10 (1809+) or Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) to build
  (the published single-file build is self-contained and needs no runtime)

## Building

```bash
# From the repository root
dotnet build EpicInk.sln -c Release

# Run
dotnet run --project src/EpicInk.UI
```

Or open `EpicInk.sln` in Visual Studio 2022 (17.8+) and press F5.

### Tests

The core engine (annotations, undo/redo, fading, hotkey parsing, settings) is
platform-independent and fully unit-tested:

```bash
dotnet test
```

### Release / single-file build

```bash
dotnet publish src/EpicInk.UI -c Release -r win-x64 --self-contained \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

The output lands in `src/EpicInk.UI/bin/Release/net8.0-windows/win-x64/publish/EpicInk.exe`
— a single portable executable. (A ready-made publish profile is included:
`-p:PublishProfile=win-x64`.)

## Default hotkeys

| Shortcut | Action |
| --- | --- |
| `Ctrl+Shift+1` | Toggle ink visibility |
| `Ctrl+Shift+2` | Cursor (click-through mode) |
| `Ctrl+Shift+3` | Pen |
| `Ctrl+Shift+4` | Highlighter |
| `Ctrl+Shift+5` | Text |
| `Ctrl+Shift+L` | Line |
| `Ctrl+Shift+C` | Circle / ellipse |
| `Ctrl+Shift+R` | Rectangle |
| `Ctrl+Shift+A` | Arrow |
| `Ctrl+Shift+E` | Eraser |
| `Ctrl+Shift+6` | Undo |
| `Ctrl+Shift+Y` | Redo |
| `Ctrl+Shift+7` | Clear screen |
| `Ctrl+Shift+W` | Whiteboard / blackboard |
| `Ctrl+Shift+S` | Screenshot (full screen) |

All hotkeys can be changed in **⚙ Menu → Settings → Hotkeys** (format: `Ctrl+Shift+K`).

## Auto-start with Windows

Enable **Settings → Launch EpicInk when Windows starts**. This writes
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\EpicInk` pointing at the current
executable; disabling the option removes the value. No administrator rights required.

## Data locations

| What | Where |
| --- | --- |
| Settings | `%AppData%\EpicInk\settings.json` |
| Logs | `%LocalAppData%\EpicInk\Logs\epicink-YYYYMMDD.log` |
| Screenshots | `%UserProfile%\Pictures\EpicInk\` (configurable) |

Settings are human-editable JSON; a corrupt file is backed up as
`settings.json.corrupt.bak` and replaced with defaults.

## Architecture

```
EpicInk.sln
├── src/EpicInk.Core            # Platform-independent domain (net8.0)
│   ├── Models                  #   Stroke, TextAnnotation, AppSettings, gestures…
│   ├── Interfaces              #   One interface per service
│   └── Services                #   AnnotationService, UndoRedoService (command
│                               #   pattern), FadeInkService, ToolStateService
├── src/EpicInk.Infrastructure  # Windows services (net8.0-windows)
│   ├── Hotkeys                 #   RegisterHotKey + message-only window
│   ├── Interop                 #   Win32 P/Invoke (layered/click-through styles)
│   ├── Settings                #   JSON persistence (atomic writes)
│   ├── Screenshot              #   GDI+ capture incl. layered windows
│   ├── Startup                 #   Registry Run-key registration
│   ├── Tray                    #   NotifyIcon + context menu
│   └── Logging                 #   Rolling daily file log
├── src/EpicInk.UI              # WPF shell (net8.0-windows)
│   ├── Views                   #   OverlayWindow, ToolbarWindow, SettingsWindow
│   ├── ViewModels              #   CommunityToolkit.Mvvm, strict MVVM
│   ├── Controls                #   AnnotationCanvas (visual-layer renderer)
│   ├── Rendering               #   Geometry building, pen/brush caches
│   └── Themes                  #   Dark / Light resource dictionaries
└── tests/EpicInk.Tests         # xunit tests for the core engine (net8.0)
```

### How the overlay works

The overlay is a borderless, transparent WPF window stretched across the virtual
desktop with the extended styles `WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`.
While the Cursor tool is selected the window additionally gets `WS_EX_TRANSPARENT`,
making it completely click-through; selecting any drawing tool removes that style and
installs an alpha=1 hit-test background so every pixel receives input.

### Performance notes

- Each annotation is rendered once into its own `DrawingVisual`; the WPF composition
  engine (hardware accelerated) handles dirty-region redraws — committing a stroke
  never re-renders the whole canvas.
- Pens, brushes and geometries are cached and frozen; input points closer than 1 px
  are dropped, keeping stroke memory small.
- Idle cost is effectively zero: the fade timer only runs while fading ink exists,
  and the highlight-cursor poller only while the halo is enabled.
- Freehand strokes are smoothed with Catmull-Rom interpolation rendered as cubic
  Béziers.

## Known limitations

- **Pixel-level erasing** is not implemented; the eraser removes whole strokes
  (Epic Pen's default behavior).
- **Exclusive-fullscreen games** bypass the desktop compositor and cannot show the
  overlay; use borderless-window mode instead.
- On mixed-DPI multi-monitor setups the single spanning overlay uses one DPI scale;
  annotations remain correctly positioned but may render slightly softer on the
  secondary monitor.
- Fading ink that fully dissolved is intentionally not restorable via undo.

## Roadmap ideas

Laser pointer trail, magnifier, ruler, stroke selection/move, save/load annotation
documents, pressure-sensitive stroke width, per-monitor overlay windows, installer
script (Inno Setup).

## License

Personal use project — no affiliation with Epic Pen / Tank Studios.
