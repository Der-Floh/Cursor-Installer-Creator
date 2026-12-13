using Cursor_Installer_Creator.Uninstaller.Interop;

using Microsoft.Win32;

namespace Cursor_Installer_Creator.Uninstaller;

internal sealed class SchemeUninstaller(InstalledScheme scheme, string uninstallerFileName)
{
    private const string UninstallSection = "DefaultUninstall";
    private const string UserInfWithRebootPrompt = "132";
    private const string AppKeyPrefix = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CursorScheme.";
    private const string InstallLocationValue = "InstallLocation";

    private readonly InstalledScheme _scheme = scheme ?? throw new ArgumentNullException(nameof(scheme));
    private readonly string _uninstallerFileName = uninstallerFileName ?? throw new ArgumentNullException(nameof(uninstallerFileName));

    public void Uninstall()
    {
        if (!IsRegisteredHere())
            throw new InvalidOperationException($"Windows doesn't list {_scheme.Name} as installed in {_scheme.InstallDirectory}.");

        var wasInUse = ActivePointers.ComeFrom(_scheme);
        SetupApi.InstallHinfSection(IntPtr.Zero, IntPtr.Zero, $"{UninstallSection} {UserInfWithRebootPrompt} {_scheme.InfPath}", 0);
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
        using var appKey = root.OpenSubKey(AppKeyPrefix + Path.GetFileName(_scheme.InstallDirectory));
        return appKey?.GetValue(InstallLocationValue) is string location && IsSameFolder(location, _scheme.InstallDirectory);
    }

    private void RemoveInstallFolder()
    {
        File.Delete(_scheme.InfPath);
        File.Delete(Path.Combine(_scheme.InstallDirectory, _uninstallerFileName));
        DeleteIfEmpty(_scheme.InstallDirectory);
        DeleteIfEmpty(Path.GetDirectoryName(_scheme.InstallDirectory));
    }

    private static bool IsSameFolder(string first, string second)
        => string.Equals(first.TrimEnd('\\'), second.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    private static void DeleteIfEmpty(string? directory)
    {
        if (directory is not null && Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
            Directory.Delete(directory);
    }
}
