using System.Runtime.InteropServices;

namespace Cursor_Installer_Creator.Setup.Interop;

internal static class User32
{
    public const uint SpiSetCursors = 0x0057;
    public const uint SpifUpdateIniFile = 0x01;
    public const uint SpifSendChange = 0x02;
    public const uint ScClose = 0xF060;
    public const uint MfByCommand = 0x0000;
    public const uint MfGrayed = 0x0001;
    public const uint WmSetIcon = 0x0080;
    public const int IconSmall = 0;
    public const int IconBig = 1;
    public const uint ImageCursor = 2;
    public const uint LrLoadFromFile = 0x0010;
    public const int SmCxIcon = 11;

    [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
    public static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", ExactSpelling = true)]
    public static extern IntPtr GetSystemMenu(IntPtr window, [MarshalAs(UnmanagedType.Bool)] bool revert);

    [DllImport("user32.dll", ExactSpelling = true)]
    public static extern int EnableMenuItem(IntPtr menu, uint item, uint enable);

    [DllImport("user32.dll", EntryPoint = "LoadImageW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    public static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int width, int height, uint load);

    [DllImport("user32.dll", ExactSpelling = true)]
    public static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SystemParametersInfo(uint action, uint parameter, IntPtr value, uint flags);
}
