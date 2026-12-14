using System.Runtime.Versioning;

namespace Cursor_Installer_Creator.Service.SystemCursorServ;

public interface ISystemCursorService
{
    /// <summary>
    /// Makes Windows reload its pointers from the current pointer settings, so a scheme that Windows Setup just installed
    /// shows right away instead of after the next sign-in.
    /// </summary>
    [SupportedOSPlatform("windows")]
    void ReloadCursors();
}
