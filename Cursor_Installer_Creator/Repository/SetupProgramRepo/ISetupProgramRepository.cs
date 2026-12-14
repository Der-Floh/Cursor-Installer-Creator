namespace Cursor_Installer_Creator.Repository.SetupProgramRepo;

/// <summary>
/// Supplies the setup program, which installs a package attached to its own file and uninstalls a scheme when it sits
/// in that scheme's install folder.
/// </summary>
public interface ISetupProgramRepository
{
    /// <summary>
    /// Gets the setup program as it is, to put in front of a package in a setup file.
    /// </summary>
    ReadOnlyMemory<byte> GetSetupProgram();

    /// <summary>
    /// Gets the uninstaller, a build of the setup program with its own icon, compressed in the SZDD format, to ship with
    /// a package. Windows Setup expands it into a new file on install, so the installed uninstaller never inherits the
    /// downloaded-from-the-internet mark of a package and starts without a SmartScreen or security warning.
    /// </summary>
    ReadOnlyMemory<byte> GetCompressedUninstaller();
}
