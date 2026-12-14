namespace Cursor_Installer_Creator.Setup;

internal static class DialogText
{
    public const string GenericTitle = "Cursor scheme setup";
    public const string GenericFailure = "Cursor scheme setup couldn't continue";
    public const string UnknownOptions = "Cursor scheme setup doesn't know these options";
    public const string OptionsTitle = "Cursor scheme setup options";
    public const string InstallButton = "Install";
    public const string JustForMe = "Just for me";
    public const string ForEveryone = "For everyone on this PC";
    public const string ShowCredits = "Show credits";
    public const string HideCredits = "Hide credits";
    public const string OpenMouseSettings = "Open Mouse settings";
    public const string UninstallProgressDetails = "Removing the pointer files. If this scheme is in use, Windows switches back to its default pointers.";

    private static readonly string Paragraph = Environment.NewLine + Environment.NewLine;

    public static readonly string Options = $"/quiet installs or uninstalls without showing any windows. The exit code is 0 when it worked.{Environment.NewLine}/allusers or /currentuser chooses who the scheme is installed for, when the package lets you choose.";

    public static string Usage(IEnumerable<string> unrecognized) => $"Unknown: {string.Join(" ", unrecognized)}{Paragraph}{Options}";

    public static string InstallTitle(string schemeName) => $"Install {schemeName}";

    public static string InstallQuestion(string schemeName) => $"Install the {schemeName} pointers?";

    public static string InstallDetails(SchemeInf scheme, bool allUsers, bool requiresElevation)
    {
        if (scheme is null)
            throw new ArgumentNullException(nameof(scheme));

        List<string> sentences = [];
        if (scheme.Provider is { Length: > 0 } provider)
            sentences.Add($"Pointers by {provider}.");
        if (!scheme.CanChooseScope)
            sentences.Add((allUsers ? "They're installed for everyone on this PC" : "They're installed for your user account") + (requiresElevation ? ", so Windows asks for administrator approval." : "."));

        var use = scheme.SwitchToScheme ? "Windows switches to them right away" : "You can then pick them in Mouse settings";
        sentences.Add(use + (scheme.HasAppEntry ? ", and Settings > Apps can remove them again." : "."));

        var summary = string.Join(" ", sentences);
        return scheme.Description is { Length: > 0 } description ? description + Paragraph + summary : summary;
    }

    public static string? Credits(SchemeInf scheme)
    {
        if (scheme is null)
            throw new ArgumentNullException(nameof(scheme));

        List<string> parts = [];
        if (scheme.Artist is { Length: > 0 } artist)
            parts.Add($"Artwork by {artist}");
        if (scheme.License is { Length: > 0 } license)
            parts.Add(license.IndexOf('\n') >= 0 ? "License:" + Environment.NewLine + license : $"License: {license}");

        return parts.Count == 0 ? null : string.Join(Paragraph, parts);
    }

    public static string Installing(string schemeName) => $"Installing {schemeName}";

    public static string InstallProgressDetails(SchemeInf scheme)
        => scheme.SwitchToScheme
            ? "Copying the pointer files and switching to the new scheme."
            : "Copying the pointer files and adding the scheme to Mouse settings.";

    public static string Installed(string schemeName) => $"{schemeName} is installed";

    public static string InstalledDetails(SchemeInf scheme)
    {
        if (scheme is null)
            throw new ArgumentNullException(nameof(scheme));

        if (scheme.SwitchToScheme)
        {
            return scheme.HasAppEntry
                ? "The new pointers are in use. To remove them, use Settings > Apps."
                : "The new pointers are in use. Mouse settings lists them as a pointer scheme.";
        }

        var use = $"To use them, choose {scheme.Name} on the Pointers tab of Mouse settings.";
        return scheme.HasAppEntry ? use + " To remove them, use Settings > Apps." : use;
    }

    public static string InstallFailed(string schemeName) => $"Couldn't install {schemeName}";

    public static string FixedScope(SchemeInf scheme)
        => scheme.AllUsers
            ? $"{scheme.Name} can only be installed for everyone on this PC."
            : $"{scheme.Name} can only be installed for your user account.";

    public static string UninstallTitle(string schemeName) => $"Uninstall {schemeName}";

    public static string Uninstalling(string schemeName) => $"Uninstalling {schemeName}";

    public static string UninstallFailed(string schemeName) => $"Couldn't uninstall {schemeName}";
}
