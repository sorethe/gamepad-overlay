namespace GamepadOverlay.Core;

/// <summary>
/// Abstract access to XInput-style controllers. Implementations must return an
/// empty list instead of throwing when the platform API or a controller is
/// unavailable.
/// </summary>
public interface IControllerProvider
{
    /// <summary>
    /// Writes connected controller indices into <paramref name="destination"/>
    /// and returns the number written. Entries may be in any order.
    /// </summary>
    int GetConnectedIndices(Span<int> destination);

    /// <summary>Reads the current state of one controller, if it is connected.</summary>
    bool TryReadState(int index, out RawGamepadState state);
}
