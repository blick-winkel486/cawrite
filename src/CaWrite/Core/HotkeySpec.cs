namespace CaWrite.Core;

/// <summary>
/// 把 "Ctrl+Alt+Q" 这类配置字符串解析成 RegisterHotKey 需要的修饰键与虚拟键码。
/// 纯逻辑，不引用 WinForms / WPF。
/// </summary>
public static class HotkeySpec
{
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;

    public readonly record struct Parsed(uint Modifiers, uint VirtualKey);

    private static readonly Dictionary<string, uint> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["esc"] = 0x1B,
        ["escape"] = 0x1B,
        ["space"] = 0x20,
        ["tab"] = 0x09,
        ["enter"] = 0x0D,
        ["return"] = 0x0D,
        ["backspace"] = 0x08,
        ["delete"] = 0x2E,
        ["insert"] = 0x2D,
        ["home"] = 0x24,
        ["end"] = 0x23,
        ["pageup"] = 0x21,
        ["pagedown"] = 0x22,
        ["left"] = 0x25,
        ["up"] = 0x26,
        ["right"] = 0x27,
        ["down"] = 0x28,
        ["pause"] = 0x13,
        ["printscreen"] = 0x2C,
        ["plus"] = 0xBB,
        ["minus"] = 0xBD,
        ["comma"] = 0xBC,
        ["period"] = 0xBE
    };

    public static bool TryParse(string text, out Parsed parsed, out string error)
    {
        parsed = default;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "热键为空";
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            error = "热键为空";
            return false;
        }

        var modifiers = 0u;
        for (var index = 0; index < parts.Length - 1; index++)
        {
            switch (parts[index].ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= ModControl;
                    break;
                case "alt":
                    modifiers |= ModAlt;
                    break;
                case "shift":
                    modifiers |= ModShift;
                    break;
                case "win":
                case "windows":
                    modifiers |= ModWin;
                    break;
                default:
                    error = $"未知修饰键：{parts[index]}";
                    return false;
            }
        }

        if (!TryParseVirtualKey(parts[^1], out var virtualKey, out error))
        {
            return false;
        }

        parsed = new Parsed(modifiers, virtualKey);
        return true;
    }

    private static bool TryParseVirtualKey(string name, out uint virtualKey, out string error)
    {
        virtualKey = 0;
        error = string.Empty;

        if (name.Length == 1)
        {
            var character = char.ToUpperInvariant(name[0]);
            if ((character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9'))
            {
                virtualKey = character;
                return true;
            }
        }

        if (name.Length is >= 2 and <= 3
            && (name[0] == 'F' || name[0] == 'f')
            && int.TryParse(name[1..], out var functionKey)
            && functionKey is >= 1 and <= 24)
        {
            virtualKey = (uint)(0x70 + functionKey - 1);
            return true;
        }

        if (NamedKeys.TryGetValue(name, out virtualKey))
        {
            return true;
        }

        error = $"未知按键：{name}";
        return false;
    }
}