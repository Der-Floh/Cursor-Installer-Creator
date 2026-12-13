namespace Cursor_Installer_Creator.Setup;

internal static class DialogText
{
    public const string GenericTitle = "Cursor scheme setup";
    public const string GenericFailure = "Cursor scheme setup couldn't continue";
    public const string InstallButton = "Install";
    public const string InstallProgressDetails = "Copying the pointer files and switching to the new scheme.";
    public const string UninstallProgressDetails = "Removing the pointer files. If this scheme is in use, Windows switches back to its default pointers.";

    public static string InstallTitle(string schemeName) => $"Install {schemeName}";

    public static string InstallQuestion(string schemeName) => $"Install the {schemeName} pointers?";

    public static string InstallDetails(SchemeInf scheme, bool requiresElevation)
    {
        if (scheme is null)
            throw new ArgumentNullException(nameof(scheme));

        var byline = scheme.Provider is { Length: > 0 } provider ? $"Pointers by {provider}. " : string.Empty;
        var audience = scheme.AllUsers ? "They're installed for everyone on this PC" : "They're installed for your user account";
        var approval = requiresElevation ? ", so Windows asks for administrator approval." : ".";
        var removal = scheme.HasAppEntry ? " Windows switches to them right away, and Settings > Apps can remove them again." : " Windows switches to them right away.";
        return byline + audience + approval + removal;
    }

    public static string Installing(string schemeName) => $"Installing {schemeName}";

    public static string Installed(string schemeName) => $"{schemeName} is installed";

    public static string InstalledDetails(SchemeInf scheme)
        => scheme.HasAppEntry
            ? "The new pointers are in use. To remove them, use Settings > Apps."
            : "The new pointers are in use. Mouse settings lists them as a pointer scheme.";

    public static string InstallFailed(string schemeName) => $"Couldn't install {schemeName}";

    public static string UninstallTitle(string schemeName) => $"Uninstall {schemeName}";

    public static string Uninstalling(string schemeName) => $"Uninstalling {schemeName}";

    public static string UninstallFailed(string schemeName) => $"Couldn't uninstall {schemeName}";
}
