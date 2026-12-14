using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.SettingsServ;

public interface ISettingsService
{
    AppSettings Current { get; }
    event EventHandler<AppSettings>? Changed;
    void Update(Func<AppSettings, AppSettings> change);
}
