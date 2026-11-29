namespace GamepadOverlay.Core;

/// <summary>
/// A controller chosen for the current frame. <see cref="Disconnected"/> is
/// returned whenever no controller is available or the selected one vanished.
/// </summary>
public readonly record struct ControllerFrame(bool Connected, int Index, RawGamepadState State)
{
    public static readonly ControllerFrame Disconnected = new(false, -1, default);

    public static ControllerFrame From(int index, RawGamepadState state) => new(true, index, state);
}
