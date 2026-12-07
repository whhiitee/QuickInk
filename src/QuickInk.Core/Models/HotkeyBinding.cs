namespace QuickInk.Core.Models;

/// <summary>
/// Modifier flags aligned with Win32 RegisterHotKey MOD_* constants.
/// </summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8
}

/// <summary>
/// Represents a global hotkey combination using Win32 virtual key codes.
/// </summary>
public readonly record struct HotkeyBinding(HotkeyModifiers Modifiers, int VirtualKey)
{
    /// <summary>
    /// Default hotkey: F9 (VK_F9 = 0x78) with no modifiers for instant 1-key activation.
    /// </summary>
    public static readonly HotkeyBinding Default = new(HotkeyModifiers.None, 0x78);

    private static readonly Dictionary<string, int> NameToVk = BuildNameToVkMap();
    private static readonly Dictionary<int, string> VkToName = BuildVkToNameMap();

    public bool IsValid => VirtualKey > 0 && VkToName.ContainsKey(VirtualKey);

    public string ToDisplayString()
    {
        if (!IsValid)
            return "F9";

        var parts = new List<string>(4);
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");

        parts.Add(VkToName.TryGetValue(VirtualKey, out var name) ? name : $"0x{VirtualKey:X2}");
        return string.Join("+", parts);
    }

    public static bool TryParse(string? input, out HotkeyBinding binding)
    {
        binding = default;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var tokens = input.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length == 0)
            return false;

        var modifiers = HotkeyModifiers.None;
        var vk = 0;

        for (var i = 0; i < tokens.Length; i++)
        {
            var token = tokens[i];
            if (token.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Control;
                continue;
            }
            if (token.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Alt;
                continue;
            }
            if (token.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Shift;
                continue;
            }
            if (token.Equals("Win", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("Windows", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Win;
                continue;
            }

            if (vk != 0)
                return false; // Multiple main keys not allowed

            if (!NameToVk.TryGetValue(token, out vk))
                return false;
        }

        if (vk == 0)
            return false;

        binding = new HotkeyBinding(modifiers, vk);
        return true;
    }

    public static string? GetKeyName(int virtualKey) =>
        VkToName.TryGetValue(virtualKey, out var name) ? name : null;

    private static Dictionary<string, int> BuildNameToVkMap()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 1; i <= 24; i++)
            map[$"F{i}"] = 0x70 + (i - 1);

        for (var c = 'A'; c <= 'Z'; c++)
            map[c.ToString()] = c;

        for (var d = '0'; d <= '9'; d++)
        {
            map[d.ToString()] = d;
            map[$"D{d}"] = d;
        }

        map["Pause"] = 0x13;
        map["CapsLock"] = 0x14;
        map["Space"] = 0x20;
        map["PageUp"] = 0x21;
        map["PageDown"] = 0x22;
        map["End"] = 0x23;
        map["Home"] = 0x24;
        map["Insert"] = 0x2D;
        map["Delete"] = 0x2E;
        map["PrintScreen"] = 0x2C;
        map["ScrollLock"] = 0x91;
        map["Tab"] = 0x09;
        map["Enter"] = 0x0D;
        map["Back"] = 0x08;
        map["Backspace"] = 0x08;
        map["Tilde"] = 0xC0;
        map["`"] = 0xC0;
        map["Oem3"] = 0xC0;
        map["-"] = 0xBD;
        map["="] = 0xBB;
        map["["] = 0xDB;
        map["]"] = 0xDD;
        map["\\"] = 0xDC;

        for (var n = 0; n <= 9; n++)
            map[$"NumPad{n}"] = 0x60 + n;

        map["Multiply"] = 0x6A;
        map["Add"] = 0x6B;
        map["Subtract"] = 0x6D;
        map["Divide"] = 0x6F;

        return map;
    }

    private static Dictionary<int, string> BuildVkToNameMap()
    {
        var map = new Dictionary<int, string>();

        for (var i = 1; i <= 24; i++)
            map[0x70 + (i - 1)] = $"F{i}";

        for (var c = 'A'; c <= 'Z'; c++)
            map[c] = c.ToString();

        for (var d = '0'; d <= '9'; d++)
            map[d] = d.ToString();

        map[0x13] = "Pause";
        map[0x14] = "CapsLock";
        map[0x20] = "Space";
        map[0x21] = "PageUp";
        map[0x22] = "PageDown";
        map[0x23] = "End";
        map[0x24] = "Home";
        map[0x2D] = "Insert";
        map[0x2E] = "Delete";
        map[0x2C] = "PrintScreen";
        map[0x91] = "ScrollLock";
        map[0x09] = "Tab";
        map[0x0D] = "Enter";
        map[0x08] = "Backspace";
        map[0xC0] = "`";
        map[0xBD] = "-";
        map[0xBB] = "=";
        map[0xDB] = "[";
        map[0xDD] = "]";
        map[0xDC] = "\\";

        for (var n = 0; n <= 9; n++)
            map[0x60 + n] = $"NumPad{n}";

        map[0x6A] = "Multiply";
        map[0x6B] = "Add";
        map[0x6D] = "Subtract";
        map[0x6F] = "Divide";

        return map;
    }
}
