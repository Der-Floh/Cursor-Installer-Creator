using System.Runtime.InteropServices;

namespace Cursor_Installer_Creator.Setup.Interop;

internal static class Kernel32
{
    public const uint MoveFileRenameOnly = 0x00;
    public const uint MoveFileDelayUntilReboot = 0x04;

    [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool MoveFileEx(string existingFileName, string? newFileName, uint flags);
}
