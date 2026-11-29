namespace GamepadOverlay.Core;

/// <summary>
/// Raw controller values in the shape XInput reports them. Triggers are
/// unsigned bytes (0-255) and the left thumbstick axes are signed shorts
/// (-32768 to 32767).
/// </summary>
public readonly record struct RawGamepadState(
    byte LeftTrigger,
    byte RightTrigger,
    short LeftThumbX,
    short LeftThumbY);
