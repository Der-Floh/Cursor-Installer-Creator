using System.Diagnostics;

namespace Cursor_Installer_Creator.Uninstaller;

internal static class Program
{
    private const int Succeeded = 0;
    private const int Failed = 1;
    private const int Cancelled = 1223;
    private const int LauncherExitTimeoutMilliseconds = 10000;

    private static readonly string UninstallerPath = typeof(Program).Assembly.Location;

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var runArguments = RunArguments.Parse(args);
            return runArguments is null ? StartFromTemp() : Uninstall(runArguments);
        }
        catch (Exception ex)
        {
            ErrorDialog.Show(DialogText.GenericTitle, DialogText.GenericFailure, ex.Message);
            return Failed;
        }
    }

    private static int StartFromTemp()
    {
        var installDirectory = Path.GetDirectoryName(UninstallerPath);
        var scheme = InstalledScheme.Load(installDirectory);
        using var launcher = Process.GetCurrentProcess();
        var arguments = new RunArguments(installDirectory, launcher.Id);
        var elevate = scheme.AllUsers && !Elevation.IsElevated;
        return TempCopy.Start(UninstallerPath, arguments, elevate) ? Succeeded : Cancelled;
    }

    private static int Uninstall(RunArguments arguments)
    {
        var scheme = InstalledScheme.Load(arguments.InstallDirectory);
        var uninstaller = new SchemeUninstaller(scheme, Path.GetFileName(UninstallerPath));
        var dialog = new ProgressDialog(DialogText.Title(scheme.Name), DialogText.Progress(scheme.Name), DialogText.ProgressDetails, () =>
        {
            WaitForExit(arguments.LauncherProcessId);
            uninstaller.Uninstall();
        });

        var failure = dialog.Show();
        TempCopy.ScheduleRemoval(UninstallerPath);
        if (failure is null)
            return Succeeded;

        ErrorDialog.Show(DialogText.Title(scheme.Name), DialogText.Failure(scheme.Name), failure.Message);
        return Failed;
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
