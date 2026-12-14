using Microsoft.Win32;

namespace Cursor_Installer_Creator.Setup;

internal sealed class SchemeUninstaller(SchemeInf scheme, string programPath)
{
    private const string InstallLocationValue = "InstallLocation";

    private readonly SchemeInf _scheme = scheme ?? throw new ArgumentNullException(nameof(scheme));
    private readonly string _programPath = programPath ?? throw new ArgumentNullException(nameof(programPath));

    public void Uninstall()
    {
        if (!IsRegisteredHere())
            throw new InvalidOperationException($"Windows doesn't list {_scheme.Name} as installed in {_scheme.Folder}.");

        var wasInUse = ActivePointers.ComeFrom(_scheme);
        InfSection.Run(InfSection.DefaultUninstall, _scheme.InfPath);
        if (IsRegisteredHere())
            throw new InvalidOperationException($"Windows Setup didn't remove {_scheme.Name}.");

        if (wasInUse)
            ActivePointers.ResetToWindowsDefault();

        RemoveInstallFolder();
    }

    private bool IsRegisteredHere()
    {
        var hive = _scheme.AllUsers ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
        using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var appKey = root.OpenSubKey(RegistryPaths.AppKeyPrefix + Path.GetFileName(_scheme.Folder));
        return appKey?.GetValue(InstallLocationValue) is string location && IsSameFolder(location, _scheme.Folder);
    }

    private void RemoveInstallFolder()
    {
        File.Delete(_scheme.InfPath);
        RunningProgram.MoveToTemp(_programPath);
        DeleteIfEmpty(_scheme.Folder);
        DeleteIfEmpty(Path.GetDirectoryName(_scheme.Folder));
    }

    private static bool IsSameFolder(string first, string second)
        => string.Equals(first.TrimEnd('\\'), second.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    private static void DeleteIfEmpty(string? directory)
    {
        if (directory is null || !Directory.Exists(directory) || Directory.EnumerateFileSystemEntries(directory).Any())
            return;

        try
        {
            Directory.Delete(directory);
        }
        catch (IOException)
        {
            RestartCleanup.Schedule(directory);
        }
    }
}
