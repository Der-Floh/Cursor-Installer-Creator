using Microsoft.Win32;

namespace Cursor_Installer_Creator.Setup;

internal sealed class SchemeInstaller(SchemeInf scheme)
{
    private readonly SchemeInf _scheme = scheme ?? throw new ArgumentNullException(nameof(scheme));

    public void Install()
    {
        InfSection.Run(InfSection.DefaultInstall, _scheme.InfPath);
        if (!IsRegistered())
            throw new InvalidOperationException($"Windows Setup didn't install {_scheme.Name}.");

        if (_scheme.SwitchToScheme)
            ActivePointers.Reload();
    }

    private bool IsRegistered()
    {
        using var root = RegistryKey.OpenBaseKey(_scheme.AllUsers ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64);
        using var schemes = root.OpenSubKey(_scheme.AllUsers ? RegistryPaths.MachineSchemes : RegistryPaths.UserSchemes);
        return schemes?.GetValue(_scheme.Name) is not null;
    }
}
