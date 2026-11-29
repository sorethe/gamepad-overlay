namespace GamepadOverlay.Core;

/// <summary>
/// Resolves which controller to read. In auto mode the lowest connected index
/// wins, matching XInput's player-number convention. An explicitly selected
/// index is used only while it is connected; if it disappears the overlay shows
/// its disconnected state and resumes automatically when the controller comes
/// back.
/// </summary>
public sealed class ControllerTracker
{
    private int _preferredIndex = -1;

    /// <summary>-1 selects auto (lowest connected); 0-3 selects a controller.</summary>
    public int PreferredIndex
    {
        get => Volatile.Read(ref _preferredIndex);
        set => Volatile.Write(ref _preferredIndex, value >= 0 ? value : -1);
    }

    public ControllerFrame Update(IControllerProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        Span<int> connected = stackalloc int[8];
        int count = provider.GetConnectedIndices(connected);
        if (count > connected.Length)
        {
            count = connected.Length;
        }

        int preferred = PreferredIndex;
        int selected = -1;

        if (preferred >= 0)
        {
            for (int i = 0; i < count; i++)
            {
                if (connected[i] == preferred)
                {
                    selected = preferred;
                    break;
                }
            }
        }
        else if (count > 0)
        {
            selected = connected[0];
            for (int i = 1; i < count; i++)
            {
                if (connected[i] < selected)
                {
                    selected = connected[i];
                }
            }
        }

        if (selected < 0)
        {
            return ControllerFrame.Disconnected;
        }

        return provider.TryReadState(selected, out RawGamepadState state)
            ? ControllerFrame.From(selected, state)
            : ControllerFrame.Disconnected;
    }
}
