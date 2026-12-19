using System;
using System.Runtime.InteropServices;

namespace LezoHub.Interop;

/// <summary>
/// Reparents a bot's main HWND into a WinForms host panel. This only embeds the
/// window; it does not expose bot commands or settings to the Hub.
/// </summary>
internal static class NativeWindowHost
{
    private const int GwlStyle = -16;
    private const int WsChild = 0x40000000;
    private const int WsPopup = unchecked((int)0x80000000);
    private const int WsCaption = 0x00C00000;
    private const int WsThickFrame = 0x00040000;
    private const int WsMinimizeBox = 0x00020000;
    private const int WsMaximizeBox = 0x00010000;
    private const int WsSysMenu = 0x00080000;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private const int SwShow = 5;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr child, IntPtr newParent);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr window, int index, int value);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    public static void Attach(IntPtr childWindow, IntPtr hostWindow)
    {
        if (childWindow == IntPtr.Zero || hostWindow == IntPtr.Zero)
            throw new ArgumentException("Both the bot window and host panel must be created.");

        int style = GetWindowLong(childWindow, GwlStyle);
        style &= ~(WsPopup | WsCaption | WsThickFrame | WsMinimizeBox | WsMaximizeBox | WsSysMenu);
        style |= WsChild;
        SetWindowLong(childWindow, GwlStyle, style);

        Marshal.SetLastPInvokeError(0);
        IntPtr previousParent = SetParent(childWindow, hostWindow);
        int error = Marshal.GetLastWin32Error();
        if (previousParent == IntPtr.Zero && error != 0)
            throw new InvalidOperationException($"Windows could not attach the bot window (error {error}).");

        SetWindowPos(childWindow, IntPtr.Zero, 0, 0, 1, 1,
            SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
        ShowWindow(childWindow, SwShow);
    }

    public static void Resize(IntPtr childWindow, int width, int height)
    {
        if (childWindow == IntPtr.Zero) return;
        SetWindowPos(childWindow, IntPtr.Zero, 0, 0, Math.Max(1, width), Math.Max(1, height),
            SwpNoZOrder | SwpNoActivate);
    }
}
