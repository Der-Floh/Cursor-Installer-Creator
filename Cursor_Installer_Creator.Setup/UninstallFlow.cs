using System.Diagnostics;

namespace Cursor_Installer_Creator.Setup;

internal static class UninstallFlow
{
    private const int LauncherExitTimeoutMilliseconds = 10000;

    public static int StartFromTemp(string programPath)
    {
        var installFolder = Path.GetDirectoryName(programPath);
        var scheme = SchemeInf.Load(installFolder);
        using var launcher = Process.GetCurrentProcess();
        var arguments = new RunArguments(installFolder, launcher.Id);
        var elevate = scheme.AllUsers && !Elevation.IsElevated;
        return TempCopy.Start(programPath, arguments, elevate) ? ExitCode.Succeeded : ExitCode.Cancelled;
    }

    public static int Run(RunArguments arguments, string programPath)
    {
        if (arguments is null)
            throw new ArgumentNullException(nameof(arguments));

        var scheme = SchemeInf.Load(arguments.InstallDirectory);
        var uninstaller = new SchemeUninstaller(scheme, Path.GetFileName(programPath));
        var dialog = new ProgressDialog(DialogText.UninstallTitle(scheme.Name), DialogText.Uninstalling(scheme.Name), DialogText.UninstallProgressDetails, () =>
        {
            WaitForExit(arguments.LauncherProcessId);
            uninstaller.Uninstall();
        });

        var failure = dialog.Show();
        TempCopy.ScheduleRemoval(programPath);
        if (failure is null)
            return ExitCode.Succeeded;

        MessageDialog.ShowError(DialogText.UninstallTitle(scheme.Name), DialogText.UninstallFailed(scheme.Name), failure.Message);
        return ExitCode.Failed;
    }

    private static void WaitForExit(int processId)
    {
        using var process = FindProcess(processId);
        process?.WaitForExit(LauncherExitTimeoutMilliseconds);
    }

    private static Process? FindProcess(int processId)
    {
        try
        {
            return Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
