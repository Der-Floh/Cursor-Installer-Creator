using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Repository.SettingsRepo;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Browser;

internal sealed partial class BrowserSettingsRepository(ILogger<BrowserSettingsRepository> logger) : ISettingsRepository
{
    private const string StorageModule = "settings-storage";

    public AppSettings Load()
    {
        try
        {
            var json = GetItem(Constants.SettingsStorageKey);
            return string.IsNullOrWhiteSpace(json)
                ? new AppSettings()
                : AppSettingsSerializer.Deserialize(json);
        }
        catch (Exception ex) when (ex is JSException or JsonException)
        {
            logger.LogWarning(ex, "Could not read settings from local storage, using defaults");
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            SetItem(Constants.SettingsStorageKey, AppSettingsSerializer.Serialize(settings));
        }
        catch (JSException ex)
        {
            logger.LogWarning(ex, "Could not save settings to local storage");
        }
    }

    [JSImport("getItem", StorageModule)]
    private static partial string? GetItem(string key);

    [JSImport("setItem", StorageModule)]
    private static partial void SetItem(string key, string value);
}
