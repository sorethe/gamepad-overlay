using System.Runtime.InteropServices;
using GamepadOverlay.Core;

namespace GamepadOverlay.App.XInput;

/// <summary>
/// Reads XInput state through the native library. It never opens a device,
/// hooks input or simulates input; it only calls XInputGetState.
/// </summary>
internal sealed class XInputProvider : IControllerProvider, IDisposable
{
    private const int MaxControllers = 4;
    private const uint ErrorSuccess = 0;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate uint XInputGetState(uint dwUserIndex, out XInputState pState);

    private nint _library;
    private XInputGetState? _getState;

    public XInputProvider()
    {
        foreach (string libraryName in new[] { "xinput1_4.dll", "xinput1_3.dll" })
        {
            if (!NativeLibrary.TryLoad(libraryName, out nint library))
            {
                continue;
            }

            if (NativeLibrary.TryGetExport(library, "XInputGetState", out nint function))
            {
                _library = library;
                _getState = Marshal.GetDelegateForFunctionPointer<XInputGetState>(function);
                return;
            }

            NativeLibrary.Free(library);
        }
    }

    public bool IsAvailable => _getState is not null;

    public int GetConnectedIndices(Span<int> destination)
    {
        if (_getState is null)
        {
            return 0;
        }

        int count = 0;
        for (int index = 0; index < MaxControllers && count < destination.Length; index++)
        {
            if (_getState((uint)index, out _) == ErrorSuccess)
            {
                destination[count++] = index;
            }
        }

        return count;
    }

    public bool TryReadState(int index, out RawGamepadState state)
    {
        state = default;
        if (_getState is null || index is < 0 or >= MaxControllers)
        {
            return false;
        }

        if (_getState((uint)index, out XInputState native) != ErrorSuccess)
        {
            return false;
        }

        XInputGamepad pad = native.Gamepad;
        state = new RawGamepadState(
            LeftTrigger: pad.LeftTrigger,
            RightTrigger: pad.RightTrigger,
            LeftThumbX: pad.ThumbLX,
            LeftThumbY: pad.ThumbLY,
            Buttons: (GamepadButtons)pad.Buttons,
            RightThumbX: pad.ThumbRX,
            RightThumbY: pad.ThumbRY);
        return true;
    }

    public void Dispose()
    {
        _getState = null;
        if (_library != 0)
        {
            NativeLibrary.Free(_library);
            _library = 0;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint PacketNumber;
        public XInputGamepad Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short ThumbLX;
        public short ThumbLY;
        public short ThumbRX;
        public short ThumbRY;
    }
}
