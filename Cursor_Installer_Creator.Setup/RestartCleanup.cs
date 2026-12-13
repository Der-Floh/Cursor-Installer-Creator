using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class RestartCleanup
{
    public static void Schedule(string path)
    {
        if (path is null)
            throw new ArgumentNullException(nameof(path));

        if (Elevation.IsElevated)
            Kernel32.MoveFileEx(path, null, Kernel32.MoveFileDelayUntilReboot);
    }
}
