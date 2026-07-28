namespace EpicInk.Core.Models;

/// <summary>
/// Modifier flags of a hotkey gesture. Values intentionally match the Win32
/// <c>MOD_*</c> constants so registration requires no translation.
/// </summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0x0,
    Alt = 0x1,
    Control = 0x2,
    Shift = 0x4,
    Win = 0x8,
}

/// <summary>
/// A parsed keyboard gesture such as <c>Ctrl+Shift+3</c>. The key part is kept
/// as a normalized token (e.g. "3", "L", "F5"); mapping to virtual-key codes is
/// the responsibility of the platform layer.
/// </summary>
public readonly record struct HotkeyGesture(HotkeyModifiers Modifiers, string Key)
{
    /// <summary>
    /// Parses gestures of the form <c>Ctrl+Shift+K</c>. Accepted modifier tokens:
    /// Ctrl/Control, Shift, Alt, Win/Windows (case-insensitive).
    /// </summary>
    public static bool TryParse(string? text, out HotkeyGesture gesture)
    {
        gesture = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;
        string key = string.Empty;

        string[] parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < parts.Length; i++)
        {
            string token = parts[i];
            bool isLast = i == parts.Length - 1;
            switch (token.ToUpperInvariant())
            {
                case "CTRL" or "CONTROL":
                    modifiers |= HotkeyModifiers.Control;
                    break;
                case "SHIFT":
                    modifiers |= HotkeyModifiers.Shift;
                    break;
                case "ALT":
                    modifiers |= HotkeyModifiers.Alt;
                    break;
                case "WIN" or "WINDOWS":
                    modifiers |= HotkeyModifiers.Win;
                    break;
                default:
                    if (!isLast)
                    {
                        return false; // Unknown modifier token.
                    }

                    key = token.ToUpperInvariant();
                    break;
            }
        }

        if (key.Length == 0)
        {
            return false; // Gesture consisted of modifiers only.
        }

        gesture = new HotkeyGesture(modifiers, key);
        return true;
    }

    /// <summary>Parses a gesture, throwing on invalid input. Prefer <see cref="TryParse"/> for user input.</summary>
    /// <exception cref="FormatException">The text is not a valid gesture.</exception>
    public static HotkeyGesture Parse(string text) =>
        TryParse(text, out HotkeyGesture gesture)
            ? gesture
            : throw new FormatException($"'{text}' is not a valid hotkey gesture.");

    /// <summary>Formats the gesture back into its canonical <c>Ctrl+Shift+K</c> form.</summary>
    public override string ToString()
    {
        var parts = new List<string>(4);
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(Key);
        return string.Join('+', parts);
    }
}
