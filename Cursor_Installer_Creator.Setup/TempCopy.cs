using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class TempCopy
{
    private const string FolderPrefix = "CursorSchemeUninstall-";

    public static bool Start(string programPath, RunArguments arguments, bool elevate)
    {
        if (programPath is null)
            throw new ArgumentNullException(nameof(programPath));
        if (arguments is null)
            throw new ArgumentNullException(nameof(arguments));

        var folder = Path.Combine(Path.GetTempPath(), FolderPrefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var copyPath = Path.Combine(folder, Path.GetFileName(programPath));
        File.Copy(programPath, copyPath);

        if (ProcessLauncher.TryStart(copyPath, arguments.ToString(), folder, elevate))
            return true;

        Directory.Delete(folder, recursive: true);
        return false;
    }

    public static void ScheduleRemoval(string copyPath)
    {
        if (copyPath is null)
            throw new ArgumentNullException(nameof(copyPath));

        var folder = Path.GetDirectoryName(copyPath);
        if (folder is null || !Path.GetFileName(folder).StartsWith(FolderPrefix, StringComparison.Ordinal) || !Elevation.IsElevated)
            return;

        Kernel32.MoveFileEx(copyPath, null, Kernel32.MoveFileDelayUntilReboot);
        Kernel32.MoveFileEx(folder, null, Kernel32.MoveFileDelayUntilReboot);
    }
}
