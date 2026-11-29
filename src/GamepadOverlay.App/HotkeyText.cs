using System.Windows.Input;
using GamepadOverlay.Core;

namespace GamepadOverlay.App;

internal static class HotkeyText
{
    public static string Describe(HotkeyConfig hotkey)
    {
        var parts = new List<string>(5);

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Win))
        {
            parts.Add("Win");
        }

        parts.Add(KeyName(hotkey.VirtualKey));
        return string.Join("+", parts);
    }

    private static string KeyName(int virtualKey)
    {
        if (virtualKey is >= 0x41 and <= 0x5A)
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= 0x30 and <= 0x39)
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= 0x70 and <= 0x87)
        {
            return "F" + (virtualKey - 0x6F);
        }

        Key key = KeyInterop.KeyFromVirtualKey(virtualKey);
        return key == Key.None ? $"VK 0x{virtualKey:X2}" : key.ToString();
    }
}
