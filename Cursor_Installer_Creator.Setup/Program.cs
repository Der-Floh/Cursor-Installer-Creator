namespace Cursor_Installer_Creator.Setup;

internal static class Program
{
    private static readonly string ProgramPath = typeof(Program).Assembly.Location;

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var runArguments = RunArguments.Parse(args);
            if (runArguments is not null)
                return UninstallFlow.Run(runArguments, ProgramPath);

            var payload = PackagePayload.TryRead(ProgramPath);
            return payload is null ? UninstallFlow.StartFromTemp(ProgramPath) : InstallFlow.Run(payload, args, ProgramPath);
        }
        catch (Exception ex)
        {
            MessageDialog.ShowError(DialogText.GenericTitle, DialogText.GenericFailure, ex.Message);
            return ExitCode.Failed;
        }
    }
}
