using System.Text;
using System.Text.Json;

using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Repository.SettingsRepo;

public static class AppSettingsSerializer
{
    private const string ProviderKey = "provider";
    private const string PreviewSizeKey = "previewSize";
    private const string UseLargestPreviewSizeKey = "useLargestPreviewSize";
    private const string ThemeKey = "theme";
    private const string UiScaleKey = "uiScalePercent";
    private const string CheckForUpdatesOnStartupKey = "checkForUpdatesOnStartup";
    private const string InstallUpdatesAutomaticallyKey = "installUpdatesAutomatically";
    private const string CreatePackagePreviewKey = "createPackagePreview";
    private const string PackagePreviewPointerSizeKey = "packagePreviewPointerSize";
    private const string PackagePreviewThemeKey = "packagePreviewTheme";
    private const string WindowKey = "window";
    private const string WindowWidthKey = "width";
    private const string WindowHeightKey = "height";
    private const string WindowMaximizedKey = "maximized";

    public static string Serialize(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString(ProviderKey, settings.Provider);
            writer.WriteNumber(PreviewSizeKey, settings.PreviewSize);
            writer.WriteBoolean(UseLargestPreviewSizeKey, settings.UseLargestPreviewSize);
            writer.WriteString(ThemeKey, settings.Theme.ToString());
            writer.WriteNumber(UiScaleKey, settings.UiScalePercent);
            writer.WriteBoolean(CheckForUpdatesOnStartupKey, settings.CheckForUpdatesOnStartup);
            writer.WriteBoolean(InstallUpdatesAutomaticallyKey, settings.InstallUpdatesAutomatically);
            writer.WriteBoolean(CreatePackagePreviewKey, settings.CreatePackagePreview);
            writer.WriteNumber(PackagePreviewPointerSizeKey, settings.PackagePreviewPointerSize);
            writer.WriteString(PackagePreviewThemeKey, settings.PackagePreviewTheme.ToString());
            if (settings.WindowSize is { } windowSize)
                WriteWindowSize(writer, windowSize);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    public static AppSettings Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var defaults = new AppSettings();
        if (root.ValueKind != JsonValueKind.Object)
            return defaults;

        return new AppSettings
        {
            Provider = TryGetString(root, ProviderKey) ?? defaults.Provider,
            PreviewSize = TryGetInt32(root, PreviewSizeKey) ?? defaults.PreviewSize,
            UseLargestPreviewSize = TryGetBoolean(root, UseLargestPreviewSizeKey) ?? defaults.UseLargestPreviewSize,
            Theme = Enum.TryParse<AppTheme>(TryGetString(root, ThemeKey), ignoreCase: true, out var theme) ? theme : defaults.Theme,
            UiScalePercent = TryGetInt32(root, UiScaleKey) ?? defaults.UiScalePercent,
            CheckForUpdatesOnStartup = TryGetBoolean(root, CheckForUpdatesOnStartupKey) ?? defaults.CheckForUpdatesOnStartup,
            InstallUpdatesAutomatically = TryGetBoolean(root, InstallUpdatesAutomaticallyKey) ?? defaults.InstallUpdatesAutomatically,
            CreatePackagePreview = TryGetBoolean(root, CreatePackagePreviewKey) ?? defaults.CreatePackagePreview,
            PackagePreviewPointerSize = TryGetInt32(root, PackagePreviewPointerSizeKey) is int pointerSize and >= Constants.MinimumPreviewPointerSize and <= Constants.MaximumPreviewPointerSize
                ? pointerSize
                : defaults.PackagePreviewPointerSize,
            PackagePreviewTheme = Enum.TryParse<PreviewThemeChoice>(TryGetString(root, PackagePreviewThemeKey), ignoreCase: true, out var previewTheme) && Enum.IsDefined(previewTheme)
                ? previewTheme
                : defaults.PackagePreviewTheme,
            WindowSize = TryGetWindowSize(root),
        };
    }

    private static void WriteWindowSize(Utf8JsonWriter writer, WindowSize windowSize)
    {
        writer.WriteStartObject(WindowKey);
        writer.WriteNumber(WindowWidthKey, windowSize.Width);
        writer.WriteNumber(WindowHeightKey, windowSize.Height);
        writer.WriteBoolean(WindowMaximizedKey, windowSize.IsMaximized);
        writer.WriteEndObject();
    }

    private static WindowSize? TryGetWindowSize(JsonElement root)
    {
        if (!root.TryGetProperty(WindowKey, out var window) || window.ValueKind != JsonValueKind.Object)
            return null;

        return TryGetPositiveNumber(window, WindowWidthKey) is { } width && TryGetPositiveNumber(window, WindowHeightKey) is { } height
            ? new WindowSize(width, height, TryGetBoolean(window, WindowMaximizedKey) ?? false)
            : null;
    }

    private static string? TryGetString(JsonElement root, string key)
        => root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? TryGetInt32(JsonElement element, string key)
        => element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : null;

    private static bool? TryGetBoolean(JsonElement element, string key)
        => element.TryGetProperty(key, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;

    private static double? TryGetPositiveNumber(JsonElement element, string key)
        => element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number && value.GetDouble() > 0
            ? value.GetDouble()
            : null;
}
