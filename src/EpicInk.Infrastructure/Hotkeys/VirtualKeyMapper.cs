namespace EpicInk.Infrastructure.Hotkeys;

/// <summary>
/// Maps the normalized key token of a <see cref="Core.Models.HotkeyGesture"/>
/// ("3", "L", "F5", "SPACE", …) to a Win32 virtual-key code.
/// </summary>
public static class VirtualKeyMapper
{
    private static readonly Dictionary<string, uint> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SPACE"] = 0x20,
        ["TAB"] = 0x09,
        ["ENTER"] = 0x0D,
        ["RETURN"] = 0x0D,
        ["ESC"] = 0x1B,
        ["ESCAPE"] = 0x1B,
        ["BACKSPACE"] = 0x08,
        ["DELETE"] = 0x2E,
        ["DEL"] = 0x2E,
        ["INSERT"] = 0x2D,
        ["HOME"] = 0x24,
        ["END"] = 0x23,
        ["PAGEUP"] = 0x21,
        ["PAGEDOWN"] = 0x22,
        ["LEFT"] = 0x25,
        ["UP"] = 0x26,
        ["RIGHT"] = 0x27,
        ["DOWN"] = 0x28,
        ["PLUS"] = 0xBB,   // VK_OEM_PLUS
        ["MINUS"] = 0xBD,  // VK_OEM_MINUS
        ["COMMA"] = 0xBC,  // VK_OEM_COMMA
        ["PERIOD"] = 0xBE, // VK_OEM_PERIOD
        ["TILDE"] = 0xC0,  // VK_OEM_3
    };

    /// <summary>
    /// Tries to resolve a key token to its virtual-key code.
    /// Supports A–Z, 0–9, F1–F24 and the named keys above.
    /// </summary>
    public static bool TryGetVirtualKey(string key, out uint virtualKey)
    {
        virtualKey = 0;
        if (string.IsNullOrEmpty(key))
        {
            return false;
        }

        if (key.Length == 1)
        {
            char c = char.ToUpperInvariant(key[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                virtualKey = c; // VK codes for A–Z and 0–9 equal their ASCII values.
                return true;
            }

            return false;
        }

        if ((key[0] is 'F' or 'f') && int.TryParse(key.AsSpan(1), out int fn) && fn is >= 1 and <= 24)
        {
            virtualKey = (uint)(0x70 + fn - 1); // VK_F1 = 0x70
            return true;
        }

        return NamedKeys.TryGetValue(key, out virtualKey);
    }
}
