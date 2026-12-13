namespace Cursor_Installer_Creator.Setup;

internal static class InstallFlow
{
    private const string ElevatedSwitch = "/elevated";
    private const string WorkFolderPrefix = "CursorSchemeSetup-";

    public static int Run(PackagePayload payload, string[] args, string programPath)
    {
        if (payload is null)
            throw new ArgumentNullException(nameof(payload));

        var workFolder = Path.Combine(Path.GetTempPath(), WorkFolderPrefix + Guid.NewGuid().ToString("N"));
        try
        {
            payload.ExtractTo(workFolder);
            var scheme = SchemeInf.Load(workFolder);
            var requiresElevation = scheme.AllUsers && !Elevation.IsElevated;
            if (!args.Contains(ElevatedSwitch, StringComparer.Ordinal))
            {
                var confirmDialog = new ConfirmDialog(DialogText.InstallTitle(scheme.Name), DialogText.InstallQuestion(scheme.Name), DialogText.InstallDetails(scheme, requiresElevation), DialogText.InstallButton, requiresElevation);
                if (!confirmDialog.Show())
                    return ExitCode.Cancelled;

                if (requiresElevation)
                    return ProcessLauncher.TryStart(programPath, ElevatedSwitch, Path.GetDirectoryName(programPath), elevate: true) ? ExitCode.Succeeded : ExitCode.Cancelled;
            }

            var installer = new SchemeInstaller(scheme);
            var failure = new ProgressDialog(DialogText.InstallTitle(scheme.Name), DialogText.Installing(scheme.Name), DialogText.InstallProgressDetails, installer.Install).Show();
            if (failure is not null)
            {
                MessageDialog.ShowError(DialogText.InstallTitle(scheme.Name), DialogText.InstallFailed(scheme.Name), failure.Message);
                return ExitCode.Failed;
            }

            MessageDialog.ShowInformation(DialogText.InstallTitle(scheme.Name), DialogText.Installed(scheme.Name), DialogText.InstalledDetails(scheme));
            return ExitCode.Succeeded;
        }
        finally
        {
            TryDeleteFolder(workFolder);
        }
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
