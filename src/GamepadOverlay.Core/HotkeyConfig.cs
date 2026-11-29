using System.Text.Json.Serialization;

namespace GamepadOverlay.Core;

/// <summary>Flags use the same bit values as the Win32 MOD_* constants.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x1,
    Control = 0x2,
    Shift = 0x4,
    Win = 0x8,
}

public readonly record struct HotkeyConfig(HotkeyModifiers Modifiers, int VirtualKey)
{
    public static HotkeyConfig Default => new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x4F); // Ctrl+Shift+O

    [JsonIgnore]
    public bool IsValid =>
        Modifiers != HotkeyModifiers.None &&
        VirtualKey is > 0 and < 0x100;
}
