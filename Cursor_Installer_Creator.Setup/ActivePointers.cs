using Cursor_Installer_Creator.Setup.Interop;

using Microsoft.Win32;

namespace Cursor_Installer_Creator.Setup;

internal static class ActivePointers
{
    private const string SchemeSourceValue = "Scheme Source";
    private const int NoSchemeSource = 0;
    private const int SystemSchemeSource = 2;

    private static readonly string[] WindowsDefaultSchemeNames = ["Windows Aero", "Windows Default"];

    private static readonly string[] PointerValueNames =
    [
        "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No", "SizeNS",
        "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Pin", "Person",
    ];

    public static bool ComeFrom(SchemeInf scheme)
    {
        if (scheme is null)
            throw new ArgumentNullException(nameof(scheme));

        using var key = Registry.CurrentUser.OpenSubKey(RegistryPaths.Cursors);
        if (key is null)
            return false;

        if (string.Equals(key.GetValue(null) as string, scheme.Name, StringComparison.OrdinalIgnoreCase))
            return true;

        var folderPrefix = scheme.Folder.TrimEnd('\\') + "\\";
        return PointerValueNames.Any(name => (key.GetValue(name) as string ?? string.Empty).StartsWith(folderPrefix, StringComparison.OrdinalIgnoreCase));
    }

    public static void ResetToWindowsDefault()
    {
        var (schemeName, paths) = FindWindowsDefaultScheme();
        using (var key = Registry.CurrentUser.CreateSubKey(RegistryPaths.Cursors))
        {
            for (var i = 0; i < PointerValueNames.Length; i++)
                key.SetValue(PointerValueNames[i], i < paths.Length ? paths[i] : string.Empty, RegistryValueKind.ExpandString);

            key.SetValue(string.Empty, schemeName ?? string.Empty);
            key.SetValue(SchemeSourceValue, schemeName is null ? NoSchemeSource : SystemSchemeSource, RegistryValueKind.DWord);
        }

        Reload();
    }

    public static void Reload()
        => User32.SystemParametersInfo(User32.SpiSetCursors, 0, IntPtr.Zero, User32.SpifUpdateIniFile | User32.SpifSendChange);

    private static (string? Name, string[] Paths) FindWindowsDefaultScheme()
    {
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var schemes = root.OpenSubKey(RegistryPaths.MachineSchemes);
        foreach (var name in WindowsDefaultSchemeNames)
        {
            if (schemes?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is string value)
                return (name, value.Split(',').Take(PointerValueNames.Length).ToArray());
        }

        return (null, []);
    }
}
