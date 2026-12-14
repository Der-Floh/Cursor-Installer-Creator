using System.Runtime.InteropServices;

namespace Cursor_Installer_Creator.Setup.Interop;

internal static class SetupApi
{
    [DllImport("setupapi.dll", EntryPoint = "InstallHinfSectionW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    public static extern void InstallHinfSection(IntPtr window, IntPtr module, string commandLine, int showCommand);
}
