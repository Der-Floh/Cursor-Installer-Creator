namespace Cursor_Installer_Creator.Data;

public sealed class InstallLayout
{
    private const int LocalAppDataDirectoryId = 16412;
    private const int ProgramFilesDirectoryId = 16422;
    private const int UserSchemeSource = 1;
    private const int SystemSchemeSource = 2;
    private const string SchemesFolder = "Cursor Schemes";
    private const string CurrentUserSchemesKey = @"Control Panel\Cursors\Schemes";
    private const string AllUsersSchemesKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Cursors\Schemes";
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

    public InstallScope Scope { get; }
    public string FolderName { get; }

    private InstallLayout(InstallScope scope, string folderName)
    {
        Scope = scope;
        FolderName = folderName;
    }

    public int DirectoryId => Scope switch
    {
        InstallScope.CurrentUser => LocalAppDataDirectoryId,
        InstallScope.AllUsers => ProgramFilesDirectoryId,
        _ => throw new NotSupportedException($"Unsupported install scope: {Scope}"),
    };

    public string RelativeDirectory => Scope switch
    {
        InstallScope.CurrentUser => $@"Programs\{SchemesFolder}\{FolderName}",
        InstallScope.AllUsers => $@"{SchemesFolder}\{FolderName}",
        _ => throw new NotSupportedException($"Unsupported install scope: {Scope}"),
    };

    public string RegistryRoot => Scope switch
    {
        InstallScope.CurrentUser => "HKCU",
        InstallScope.AllUsers => "HKLM",
        _ => throw new NotSupportedException($"Unsupported install scope: {Scope}"),
    };

    public string SchemesKey => Scope switch
    {
        InstallScope.CurrentUser => CurrentUserSchemesKey,
        InstallScope.AllUsers => AllUsersSchemesKey,
        _ => throw new NotSupportedException($"Unsupported install scope: {Scope}"),
    };

    public int SchemeSource => Scope switch
    {
        InstallScope.CurrentUser => UserSchemeSource,
        InstallScope.AllUsers => SystemSchemeSource,
        _ => throw new NotSupportedException($"Unsupported install scope: {Scope}"),
    };

    public string PowerShellSchemesKey => $@"{RegistryRoot}:\{SchemesKey}";

    public string AppKey => $@"{UninstallKey}\CursorScheme.{FolderName}";

    public bool RequiresAdmin => Scope == InstallScope.AllUsers;

    public static InstallLayout For(InfFile infFile)
    {
        ArgumentNullException.ThrowIfNull(infFile);
        return new InstallLayout(infFile.Scope, ToFolderName(infFile.SchemeName));
    }

    public static InstallScope? FindSchemesKeyScope(string root, string path)
    {
        if (root.Equals("HKCU", StringComparison.OrdinalIgnoreCase) && path.Equals(CurrentUserSchemesKey, StringComparison.OrdinalIgnoreCase))
            return InstallScope.CurrentUser;

        if (root.Equals("HKLM", StringComparison.OrdinalIgnoreCase) && path.Equals(AllUsersSchemesKey, StringComparison.OrdinalIgnoreCase))
            return InstallScope.AllUsers;

        return null;
    }

    public static bool IsAppKey(string path) => path.StartsWith(UninstallKey + @"\", StringComparison.OrdinalIgnoreCase);

    private static string ToFolderName(string? schemeName)
    {
        var name = string.IsNullOrWhiteSpace(schemeName) ? Constants.DefaultInstallerSchemeName : schemeName;
        var safe = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '.' ? c : '_')).Trim(' ', '.');
        return safe.Length == 0 ? Constants.DefaultInstallerSchemeName : safe;
    }
}
