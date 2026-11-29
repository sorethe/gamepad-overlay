using System.Runtime.InteropServices;

namespace GamepadOverlay.App.Interop;

internal static class NativeMethods
{
    public const int GwlExStyle = -20;

    public const long WsExLayered = 0x00080000L;
    public const long WsExTransparent = 0x00000020L;
    public const long WsExNoActivate = 0x08000000L;
    public const long WsExToolWindow = 0x00000080L;

    public const uint SwpNoSize = 0x0001;
    public const uint SwpNoMove = 0x0002;
    public const uint SwpNoZOrder = 0x0004;
    public const uint SwpNoActivate = 0x0010;
    public const uint SwpFrameChanged = 0x0020;

    public const int WmHotkey = 0x0312;
    public const uint ModNoRepeat = 0x4000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern nint SetWindowLongPtr(nint hWnd, int nIndex, nint dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        nint hWnd,
        nint hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterHotKey(nint hWnd, int id);

    public static long GetExtendedStyle(nint hWnd) => GetWindowLongPtr(hWnd, GwlExStyle).ToInt64();

    public static void SetExtendedStyle(nint hWnd, long style)
    {
        SetWindowLongPtr(hWnd, GwlExStyle, (nint)style);
        SetWindowPos(
            hWnd,
            0,
            0,
            0,
            0,
            0,
            SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
    }
}
