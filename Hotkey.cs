using System.Windows.Input;

namespace KillAny;

[Flags]
internal enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008
}

internal readonly record struct Hotkey(HotkeyModifiers Modifiers, Key Key)
{
    public static bool TryParse(string? text, out Hotkey hotkey)
    {
        hotkey = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        string[] parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return false;

        HotkeyModifiers modifiers = HotkeyModifiers.None;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            switch (parts[i].ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= HotkeyModifiers.Control;
                    break;
                case "alt":
                    modifiers |= HotkeyModifiers.Alt;
                    break;
                case "shift":
                    modifiers |= HotkeyModifiers.Shift;
                    break;
                case "win":
                case "windows":
                    modifiers |= HotkeyModifiers.Win;
                    break;
                default:
                    return false;
            }
        }

        if (!TryParseKey(parts[^1], out Key key))
            return false;

        hotkey = new Hotkey(modifiers, key);
        return true;
    }

    private static bool TryParseKey(string text, out Key key)
    {
        key = Key.None;
        string value = text.Trim();
        if (value.Length == 0)
            return false;

        string upper = value.ToUpperInvariant();

        switch (upper)
        {
            case "ESC":
            case "ESCAPE": key = Key.Escape; return true;
            case "SPACE": key = Key.Space; return true;
            case "TAB": key = Key.Tab; return true;
            case "ENTER":
            case "RETURN": key = Key.Enter; return true;
            case "BACKSPACE": key = Key.Back; return true;
            case "INSERT": key = Key.Insert; return true;
            case "DELETE":
            case "DEL": key = Key.Delete; return true;
            case "HOME": key = Key.Home; return true;
            case "END": key = Key.End; return true;
            case "PAGEUP":
            case "PGUP": key = Key.PageUp; return true;
            case "PAGEDOWN":
            case "PGDN": key = Key.PageDown; return true;
            case "UP": key = Key.Up; return true;
            case "DOWN": key = Key.Down; return true;
            case "LEFT": key = Key.Left; return true;
            case "RIGHT": key = Key.Right; return true;
            case "PRINTSCREEN":
            case "PRTSC": key = Key.PrintScreen; return true;
            case "PAUSE": key = Key.Pause; return true;
            case "CAPSLOCK": key = Key.CapsLock; return true;
            case "NUMLOCK": key = Key.NumLock; return true;
            case "SCROLLLOCK": key = Key.Scroll; return true;
            case "CTRL":
            case "CONTROL":
            case "ALT":
            case "SHIFT":
            case "WIN":
            case "WINDOWS":
                return false;
        }

        if (upper.Length == 1)
        {
            char c = upper[0];
            if (c >= 'A' && c <= 'Z')
            {
                key = Key.A + (c - 'A');
                return true;
            }
            if (c >= '0' && c <= '9')
            {
                key = Key.D0 + (c - '0');
                return true;
            }
        }

        if (upper.Length is >= 2 and <= 3 && upper[0] == 'F' && int.TryParse(upper[1..], out int fn) && fn is >= 1 and <= 24)
        {
            key = Key.F1 + (fn - 1);
            return true;
        }

        if (Enum.TryParse(value, ignoreCase: true, out Key parsed) && parsed != Key.None)
        {
            key = parsed;
            return true;
        }

        return false;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(Key.ToString());
        return string.Join("+", parts);
    }
}
