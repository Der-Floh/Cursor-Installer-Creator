using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class InfSection
{
    public const string DefaultInstall = "DefaultInstall";
    public const string DefaultUninstall = "DefaultUninstall";

    private const string UserInfWithRebootPrompt = "132";

    public static void Run(string section, string infPath)
        => SetupApi.InstallHinfSection(IntPtr.Zero, IntPtr.Zero, $"{section} {UserInfWithRebootPrompt} {infPath}", 0);
}
