using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Repository.SettingsRepo;

public interface ISettingsRepository
{
    AppSettings Load();
    void Save(AppSettings settings);
}
