using System.ComponentModel;
using System.Diagnostics;

namespace Cursor_Installer_Creator.Setup;

internal static class ProcessLauncher
{
    private const string ElevateVerb = "runas";
    private const string ControlPanel = "control.exe";
    private const string MousePointersTab = "main.cpl,,1";
    private const int CancelledByUser = 1223;

    public static int RunElevated(string path, string arguments)
    {
        var startInfo = new ProcessStartInfo(path, arguments)
        {
            UseShellExecute = true,
            Verb = ElevateVerb,
            WorkingDirectory = Path.GetTempPath(),
        };

        try
        {
            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Windows didn't start the setup with administrator rights.");
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == CancelledByUser)
        {
            return ExitCode.Cancelled;
        }
    }

    public static void OpenLink(Uri link)
    {
        if (link is null)
            throw new ArgumentNullException(nameof(link));

        Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true })?.Dispose();
    }

    public static void OpenMousePointerSettings()
        => Process.Start(new ProcessStartInfo(ControlPanel, MousePointersTab) { UseShellExecute = true })?.Dispose();
}
