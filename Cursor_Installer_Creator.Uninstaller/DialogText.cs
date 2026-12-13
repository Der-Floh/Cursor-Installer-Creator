namespace Cursor_Installer_Creator.Uninstaller;

internal static class DialogText
{
    public const string GenericTitle = "Cursor scheme uninstaller";
    public const string GenericFailure = "Couldn't uninstall the cursor scheme";
    public const string ProgressDetails = "Removing the pointer files. If this scheme is in use, Windows switches back to its default pointers.";

    public static string Title(string schemeName) => $"Uninstall {schemeName}";

    public static string Progress(string schemeName) => $"Uninstalling {schemeName}";

    public static string Failure(string schemeName) => $"Couldn't uninstall {schemeName}";
}
