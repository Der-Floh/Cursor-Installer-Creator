using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Repository.SettingsRepo;

namespace Cursor_Installer_Creator.Service.SettingsServ;

public sealed class SettingsService(ISettingsRepository repository) : ISettingsService
{
    public AppSettings Current { get; private set; } = repository.Load();

    public event EventHandler<AppSettings>? Changed;

    public void Update(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);

        var updated = change(Current);
        if (updated == Current)
            return;

        Current = updated;
        repository.Save(updated);
        Changed?.Invoke(this, updated);
    }
}
