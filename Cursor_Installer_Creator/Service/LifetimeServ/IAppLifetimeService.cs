namespace Cursor_Installer_Creator.Service.LifetimeServ;

public interface IAppLifetimeService
{
    event EventHandler? Exiting;
    void Shutdown();
}
