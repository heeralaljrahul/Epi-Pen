using System.Windows.Forms;
using EpicInk.Core.Interfaces;
using EpicInk.Core.Models;
using EpicInk.Infrastructure.Interop;

namespace EpicInk.Infrastructure.Hotkeys;

/// <summary>
/// Registers system-wide hotkeys through <c>RegisterHotKey</c> against a hidden
/// message-only window. Must be constructed and used on the UI thread so
/// <c>WM_HOTKEY</c> is dispatched by the application's message pump.
/// </summary>
public sealed class HotkeyManager : IHotkeyService
{
    private readonly ILogService _log;
    private readonly MessageWindow _window;
    private readonly Dictionary<int, HotkeyAction> _registrations = [];
    private int _nextId = 1;
    private bool _disposed;

    public HotkeyManager(ILogService log)
    {
        _log = log;
        _window = new MessageWindow(OnHotkeyPressed);
    }

    /// <inheritdoc />
    public event Action<HotkeyAction>? HotkeyPressed;

    /// <inheritdoc />
    public void RegisterAll(IReadOnlyDictionary<string, string> bindings)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(bindings);

        UnregisterAll();

        foreach ((string actionName, string gestureText) in bindings)
        {
            if (!Enum.TryParse(actionName, ignoreCase: true, out HotkeyAction action))
            {
                _log.Warn($"Hotkeys: unknown action '{actionName}' skipped.");
                continue;
            }

            if (!HotkeyGesture.TryParse(gestureText, out HotkeyGesture gesture))
            {
                _log.Warn($"Hotkeys: gesture '{gestureText}' for {action} is not valid and was skipped.");
                continue;
            }

            if (!VirtualKeyMapper.TryGetVirtualKey(gesture.Key, out uint virtualKey))
            {
                _log.Warn($"Hotkeys: key '{gesture.Key}' for {action} is not supported and was skipped.");
                continue;
            }

            int id = _nextId++;
            uint modifiers = (uint)gesture.Modifiers | NativeMethods.MOD_NOREPEAT;
            if (NativeMethods.RegisterHotKey(_window.Handle, id, modifiers, virtualKey))
            {
                _registrations[id] = action;
            }
            else
            {
                // Most common cause: another application already owns the combination.
                _log.Warn($"Hotkeys: could not register {gesture} for {action} (already in use?).");
            }
        }

        _log.Info($"Hotkeys: {_registrations.Count} of {bindings.Count} bindings registered.");
    }

    /// <inheritdoc />
    public void UnregisterAll()
    {
        foreach (int id in _registrations.Keys)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, id);
        }

        _registrations.Clear();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        UnregisterAll();
        _window.DestroyHandle();
        _disposed = true;
    }

    private void OnHotkeyPressed(int id)
    {
        if (_registrations.TryGetValue(id, out HotkeyAction action))
        {
            HotkeyPressed?.Invoke(action);
        }
    }

    /// <summary>
    /// Hidden message-only window (parented to HWND_MESSAGE) that receives WM_HOTKEY.
    /// </summary>
    private sealed class MessageWindow : NativeWindow
    {
        private const nint HwndMessage = -3;
        private readonly Action<int> _onHotkey;

        public MessageWindow(Action<int> onHotkey)
        {
            _onHotkey = onHotkey;
            CreateHandle(new CreateParams { Parent = HwndMessage });
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                _onHotkey((int)m.WParam);
            }

            base.WndProc(ref m);
        }
    }
}
