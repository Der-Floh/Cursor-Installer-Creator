using System.ComponentModel;
using System.Diagnostics;

using Cursor_Installer_Creator.Uninstaller.Interop;

namespace Cursor_Installer_Creator.Uninstaller;

internal static class TempCopy
{
    private const string FolderPrefix = "CursorSchemeUninstall-";
    private const string ElevateVerb = "runas";
    private const int CancelledByUser = 1223;

    public static bool Start(string uninstallerPath, RunArguments arguments, bool elevate)
    {
        if (uninstallerPath is null)
            throw new ArgumentNullException(nameof(uninstallerPath));
        if (arguments is null)
            throw new ArgumentNullException(nameof(arguments));

        var folder = Path.Combine(Path.GetTempPath(), FolderPrefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var copyPath = Path.Combine(folder, Path.GetFileName(uninstallerPath));
        File.Copy(uninstallerPath, copyPath);

        var startInfo = new ProcessStartInfo(copyPath, arguments.ToString())
        {
            UseShellExecute = elevate,
            Verb = elevate ? ElevateVerb : string.Empty,
            WorkingDirectory = folder,
        };

        try
        {
            Process.Start(startInfo)?.Dispose();
            return true;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == CancelledByUser)
        {
            Directory.Delete(folder, recursive: true);
            return false;
        }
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
