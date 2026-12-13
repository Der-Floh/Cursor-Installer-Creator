using System.ComponentModel;
using System.Diagnostics;

namespace Cursor_Installer_Creator.Setup;

internal static class ProcessLauncher
{
    private const string ElevateVerb = "runas";
    private const int CancelledByUser = 1223;

    public static bool TryStart(string path, string arguments, string workingDirectory, bool elevate)
    {
        var startInfo = new ProcessStartInfo(path, arguments)
        {
            UseShellExecute = elevate,
            Verb = elevate ? ElevateVerb : string.Empty,
            WorkingDirectory = workingDirectory,
        };

        try
        {
            Process.Start(startInfo)?.Dispose();
            return true;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == CancelledByUser)
        {
            return false;
        }
    }
}
