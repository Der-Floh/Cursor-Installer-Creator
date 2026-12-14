using System.Runtime.InteropServices;

namespace Cursor_Installer_Creator.Setup.Interop;

internal static class Shell32
{
    [DllImport("shell32.dll", EntryPoint = "ExtractIconExW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    public static extern uint ExtractIconEx(string file, int iconIndex, out IntPtr largeIcon, out IntPtr smallIcon, uint icons);
}
