namespace Cursor_Installer_Creator.Service.UpdateServ;

public interface IUpdateService
{
    bool IsSupported { get; }
    bool CanInstallUpdates { get; }
    Task CheckForUpdateAsync(bool reportWhenUpToDate = false, CancellationToken cancellationToken = default);
}
