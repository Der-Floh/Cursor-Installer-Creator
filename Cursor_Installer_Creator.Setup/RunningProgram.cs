using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class RunningProgram
{
    private const string MovedFilePrefix = "CursorSchemeUninstall-";
    private const string MovedFileExtension = ".exe";

    public static void MoveToTemp(string programPath)
    {
        if (programPath is null)
            throw new ArgumentNullException(nameof(programPath));

        var target = Path.Combine(Path.GetTempPath(), MovedFilePrefix + Guid.NewGuid().ToString("N") + MovedFileExtension);
        RestartCleanup.Schedule(Kernel32.MoveFileEx(programPath, target, Kernel32.MoveFileRenameOnly) ? target : programPath);
    }
}
