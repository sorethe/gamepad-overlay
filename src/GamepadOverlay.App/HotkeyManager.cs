using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using GamepadOverlay.App.Interop;
using GamepadOverlay.Core;

namespace GamepadOverlay.App;

/// <summary>
/// Owns a system-wide RegisterHotKey registration on the overlay window. The
/// window handle exists even while the overlay is hidden, so the hotkey keeps
/// working while playing.
/// </summary>
internal sealed class HotkeyManager : IDisposable
{
    private const int HotkeyId = 0x0BA5;
    private const int ErrorHotkeyAlreadyRegistered = 1409;

    private readonly nint _windowHandle;
    private readonly HwndSource _source;
    private readonly Action _onHotkey;
    private bool _registered;
    private bool _disposed;

    public HotkeyManager(Window window, Action onHotkey)
    {
        _onHotkey = onHotkey;
        _windowHandle = new WindowInteropHelper(window).Handle;
        if (_windowHandle == 0)
        {
            throw new InvalidOperationException("The overlay window handle is not available yet.");
        }

        _source = HwndSource.FromHwnd(_windowHandle)
            ?? throw new InvalidOperationException("Could not attach to the overlay window message loop.");
        _source.AddHook(WndProc);
    }

    public bool IsRegistered => _registered;

    public bool Register(HotkeyConfig hotkey, out string error)
    {
        error = string.Empty;

        if (_disposed)
        {
            error = "The hotkey manager has already been disposed.";
            return false;
        }

        if (!hotkey.IsValid)
        {
            error = "The key combination is not valid.";
            return false;
        }

        Unregister();

        uint modifiers = (uint)hotkey.Modifiers | NativeMethods.ModNoRepeat;
        if (!NativeMethods.RegisterHotKey(_windowHandle, HotkeyId, modifiers, (uint)hotkey.VirtualKey))
        {
            int code = Marshal.GetLastWin32Error();
            error = code == ErrorHotkeyAlreadyRegistered
                ? "The key combination is already registered by another application."
                : new Win32Exception(code).Message;
            return false;
        }

        _registered = true;
        return true;
    }

    public void Unregister()
    {
        if (!_registered)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(_windowHandle, HotkeyId);
        _registered = false;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmHotkey && wParam == HotkeyId)
        {
            _onHotkey();
            handled = true;
        }

        return 0;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Unregister();
        _source.RemoveHook(WndProc);
    }
}
