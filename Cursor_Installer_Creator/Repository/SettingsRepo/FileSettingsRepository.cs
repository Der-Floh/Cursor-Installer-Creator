using System.Text.Json;

using Cursor_Installer_Creator.Data;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Repository.SettingsRepo;

public sealed class FileSettingsRepository(ILogger<FileSettingsRepository> logger) : ISettingsRepository
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Constants.AppName,
        Constants.SettingsFileName);

    public AppSettings Load()
    {
        if (!File.Exists(SettingsPath))
            return new AppSettings();

        try
        {
            return AppSettingsSerializer.Deserialize(File.ReadAllText(SettingsPath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning(ex, "Could not read settings from {Path}, using defaults", SettingsPath);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, AppSettingsSerializer.Serialize(settings));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not save settings to {Path}", SettingsPath);
        }
    }
}
