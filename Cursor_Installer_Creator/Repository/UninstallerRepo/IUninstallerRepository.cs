namespace Cursor_Installer_Creator.Repository.UninstallerRepo;

public interface IUninstallerRepository
{
    /// <summary>
    /// Gets the uninstaller compressed in the SZDD format. Windows Setup expands it into a new file on install, so the
    /// installed uninstaller never inherits the downloaded-from-the-internet mark of a package and starts without a
    /// SmartScreen or security warning.
    /// </summary>
    ReadOnlyMemory<byte> GetCompressedUninstaller();
}
