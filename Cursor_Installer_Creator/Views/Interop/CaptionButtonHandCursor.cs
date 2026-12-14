using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Avalonia.Controls;

namespace Cursor_Installer_Creator.Views.Interop;

// Caption buttons are non-client areas, so Windows picks their cursor instead of Avalonia.
[SupportedOSPlatform("windows")]
internal static class CaptionButtonHandCursor
{
    private const uint WmSetCursor = 0x0020;
    private const int HtMinButton = 8;
    private const int HtMaxButton = 9;
    private const int HtClose = 20;
    private const int IdcHand = 32649;

    private static readonly Win32Properties.CustomWndProcHookCallback Hook = OnWindowMessage;
    private static readonly IntPtr HandCursor = LoadCursor(IntPtr.Zero, IdcHand);

    public static void Attach(TopLevel topLevel) => Win32Properties.AddWndProcHookCallback(topLevel, Hook);

    public static void Detach(TopLevel topLevel) => Win32Properties.RemoveWndProcHookCallback(topLevel, Hook);

    private static IntPtr OnWindowMessage(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != WmSetCursor || !IsCaptionButton(GetHitTest(lParam)))
            return IntPtr.Zero;

        SetCursor(HandCursor);
        handled = true;
        return 1;
    }

    private static int GetHitTest(IntPtr lParam) => (short)(lParam.ToInt64() & 0xFFFF);

    private static bool IsCaptionButton(int hitTest) => hitTest is HtMinButton or HtMaxButton or HtClose;

    [DllImport("user32.dll", EntryPoint = "LoadCursorW")]
    private static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);

    [DllImport("user32.dll")]
    private static extern IntPtr SetCursor(IntPtr cursor);
}
