namespace Cursor_Installer_Creator.Setup;

internal static class InstallFlow
{
    private const string WorkFolderPrefix = "CursorSchemeSetup-";

    public static int Run(PackagePayload payload, SetupArguments arguments, string programPath)
    {
        if (payload is null)
            throw new ArgumentNullException(nameof(payload));
        if (arguments is null)
            throw new ArgumentNullException(nameof(arguments));

        var workFolder = Path.Combine(Path.GetTempPath(), WorkFolderPrefix + Guid.NewGuid().ToString("N"));
        try
        {
            payload.ExtractTo(workFolder);
            return Install(SchemeInf.Load(workFolder), arguments, programPath);
        }
        finally
        {
            TryDeleteFolder(workFolder);
        }
    }

    private static int Install(SchemeInf scheme, SetupArguments arguments, string programPath)
    {
        if (arguments.AllUsers is bool requested && requested != scheme.AllUsers && !scheme.CanChooseScope)
            return RejectScope(scheme, arguments);

        var allUsers = arguments.AllUsers ?? scheme.AllUsers;
        var icon = arguments.Quiet ? IntPtr.Zero : SchemeIcon.Load(scheme.IconPath);
        if (!arguments.Quiet && !arguments.Elevated)
        {
            var choice = new ConfirmDialog(scheme, allUsers, icon).Show();
            if (choice is not bool chosenAllUsers)
                return ExitCode.Cancelled;

            allUsers = chosenAllUsers;
        }

        scheme = scheme.WithScope(allUsers);
        if (allUsers && !Elevation.IsElevated && !arguments.Elevated)
            return InstallElevated(scheme, arguments, programPath, icon);

        if (arguments.Quiet)
        {
            new SchemeInstaller(scheme).Install();
            return ExitCode.Succeeded;
        }

        return InstallWithProgress(scheme, icon, showResult: !arguments.Elevated);
    }

    private static int InstallElevated(SchemeInf scheme, SetupArguments arguments, string programPath, IntPtr icon)
    {
        var exitCode = ProcessLauncher.RunElevated(programPath, arguments.ToElevatedCommandLine(allUsers: true));
        if (exitCode == ExitCode.Succeeded && !arguments.Quiet)
            ShowInstalled(scheme, icon);

        return exitCode;
    }

    private static int InstallWithProgress(SchemeInf scheme, IntPtr icon, bool showResult)
    {
        var installer = new SchemeInstaller(scheme);
        var failure = new ProgressDialog(DialogText.InstallTitle(scheme.Name), DialogText.Installing(scheme.Name), DialogText.InstallProgressDetails(scheme), icon, installer.Install).Show();
        if (failure is not null)
        {
            MessageDialog.ShowError(DialogText.InstallTitle(scheme.Name), DialogText.InstallFailed(scheme.Name), failure.Message);
            return ExitCode.Failed;
        }

        if (showResult)
            ShowInstalled(scheme, icon);

        return ExitCode.Succeeded;
    }

    private static void ShowInstalled(SchemeInf scheme, IntPtr icon)
    {
        var openMouseSettings = MessageDialog.ShowInformation(DialogText.InstallTitle(scheme.Name), DialogText.Installed(scheme.Name), DialogText.InstalledDetails(scheme), icon, scheme.SwitchToScheme ? null : DialogText.OpenMouseSettings);
        if (openMouseSettings)
            ProcessLauncher.OpenMousePointerSettings();
    }

    private static int RejectScope(SchemeInf scheme, SetupArguments arguments)
    {
        if (!arguments.Quiet)
            MessageDialog.ShowError(DialogText.InstallTitle(scheme.Name), DialogText.InstallFailed(scheme.Name), DialogText.FixedScope(scheme));

        return ExitCode.InvalidArguments;
    }

    private static void TryDeleteFolder(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
