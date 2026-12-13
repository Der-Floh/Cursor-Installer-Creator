namespace Cursor_Installer_Creator.Setup;

internal static class UninstallFlow
{
    public static int Run(SetupArguments arguments, string programPath)
    {
        if (arguments is null)
            throw new ArgumentNullException(nameof(arguments));
        if (programPath is null)
            throw new ArgumentNullException(nameof(programPath));

        Directory.SetCurrentDirectory(Path.GetTempPath());
        var scheme = SchemeInf.Load(Path.GetDirectoryName(programPath));
        if (scheme.AllUsers && !Elevation.IsElevated && !arguments.Elevated)
            return ProcessLauncher.RunElevated(programPath, arguments.ToElevatedCommandLine(allUsers: null));

        var uninstaller = new SchemeUninstaller(scheme, programPath);
        if (arguments.Quiet)
        {
            uninstaller.Uninstall();
            return ExitCode.Succeeded;
        }

        var icon = SchemeIcon.Load(scheme.IconPath);
        var failure = new ProgressDialog(DialogText.UninstallTitle(scheme.Name), DialogText.Uninstalling(scheme.Name), DialogText.UninstallProgressDetails, icon, uninstaller.Uninstall).Show();
        if (failure is null)
            return ExitCode.Succeeded;

        MessageDialog.ShowError(DialogText.UninstallTitle(scheme.Name), DialogText.UninstallFailed(scheme.Name), failure.Message);
        return ExitCode.Failed;
    }
}
