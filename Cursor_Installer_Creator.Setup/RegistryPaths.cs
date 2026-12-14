namespace Cursor_Installer_Creator.Setup;

internal static class RegistryPaths
{
    public const string Cursors = @"Control Panel\Cursors";
    public const string UserSchemes = @"Control Panel\Cursors\Schemes";
    public const string MachineSchemes = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Cursors\Schemes";
    public const string AppKeyPrefix = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CursorScheme.";
}
