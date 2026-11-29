namespace GamepadOverlay.Core;

/// <summary>
/// Raw controller values in the shape XInput reports them. Triggers are
/// unsigned bytes (0-255) and thumbstick axes are signed shorts
/// (-32768 to 32767). <see cref="Buttons"/> carries the digital button bit
/// mask; the right thumbstick is optional so existing four-argument call
/// sites keep compiling.
/// </summary>
public readonly record struct RawGamepadState(
    byte LeftTrigger,
    byte RightTrigger,
    short LeftThumbX,
    short LeftThumbY,
    GamepadButtons Buttons = GamepadButtons.None,
    short RightThumbX = 0,
    short RightThumbY = 0);
