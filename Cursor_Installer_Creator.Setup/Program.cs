namespace Cursor_Installer_Creator.Setup;

internal static class Program
{
    private static readonly string ProgramPath = typeof(Program).Assembly.Location;

    [STAThread]
    private static int Main(string[] args)
    {
        var arguments = SetupArguments.Parse(args);
        try
        {
            return Run(arguments);
        }
        catch (Exception ex)
        {
            if (!arguments.Quiet)
                MessageDialog.ShowError(DialogText.GenericTitle, DialogText.GenericFailure, ex.Message);

            return ExitCode.Failed;
        }
    }

    private static int Run(SetupArguments arguments)
    {
        if (arguments.Unrecognized.Count > 0)
        {
            if (!arguments.Quiet)
                MessageDialog.ShowError(DialogText.GenericTitle, DialogText.UnknownOptions, DialogText.Usage(arguments.Unrecognized));

            return ExitCode.InvalidArguments;
        }

        if (arguments.ShowHelp)
        {
            if (!arguments.Quiet)
                MessageDialog.ShowInformation(DialogText.GenericTitle, DialogText.OptionsTitle, DialogText.Options, IntPtr.Zero);

            return ExitCode.Succeeded;
        }

        var payload = PackagePayload.TryRead(ProgramPath);
        return payload is null ? UninstallFlow.Run(arguments, ProgramPath) : InstallFlow.Run(payload, arguments, ProgramPath);
    }
}
