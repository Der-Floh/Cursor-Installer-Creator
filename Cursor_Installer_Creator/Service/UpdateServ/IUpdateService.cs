namespace Cursor_Installer_Creator.Service.UpdateServ;

public interface IUpdateService
{
    bool IsSupported { get; }
    Task CheckForUpdateAsync(bool reportWhenUpToDate = false);
}
