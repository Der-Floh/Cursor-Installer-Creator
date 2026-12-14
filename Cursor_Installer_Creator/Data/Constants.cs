namespace Cursor_Installer_Creator.Data;

public static class Constants
{
    public const string AppName = "Cursor Installer Creator";
    public const string AppAuthor = "Der_Floh";
    public const string GithubRepoOwner = "Der-Floh";
    public const string GithubRepoName = "Cursor-Installer-Creator";
    public const string GithubRepoUrl = "https://github.com/Der-Floh/Cursor-Installer-Creator";
    public const string GithubLatestReleaseUrl = GithubRepoUrl + "/releases/latest";
    public const string SettingsFileName = "settings.json";
    public const string SettingsStorageKey = "cursor-installer-creator.settings";
    public const string WindowsDefaultAccentColor = "#0078D4";
    public const string ChicagoSignature = "$Chicago$";
    public const string WindowsNtSignature = "$Windows NT$";
    public const string DefaultDriverVersion = "1.0.0.0";
    public const string DefaultInstallerSchemeName = "My Custom Cursor";
    public const string DefaultInstallerProvider = "Your Name";
    public const string DefaultInstallerFileName = "install.inf";
    public const string UninstallerFileName = "uninstall.exe";
    public const string CompressedUninstallerFileName = "uninstall.szdd";
    public const string AllUsersInfFileName = "install-allusers.inf";
    public const string CurrentUserInfFileName = "install-currentuser.inf";
    public const string CreditsFileName = "credits.txt";
    public const string PreviewFileName = "preview.png";
    public const string ThemedPreviewFileNameFormat = "preview-{0}.png";
    public const int MinimumPreviewPointerSize = 16;
    public const int MaximumPreviewPointerSize = 256;
    public const string QuietSwitch = "/quiet";
    public const string SetupProgramFileName = "setup.exe";
    public const string SetupFileSuffix = "-Setup";
    public const string SetupPayloadMarker = "CISETUP1";
    public const string InstallDateFormat = "yyyyMMdd";
    public const string InfFileExtension = ".inf";

    public static readonly string AppVersion = typeof(Constants).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
}
