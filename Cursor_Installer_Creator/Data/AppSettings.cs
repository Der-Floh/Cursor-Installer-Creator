namespace Cursor_Installer_Creator.Data;

public sealed record AppSettings
{
    public const int DefaultPreviewSize = 32;
    public const int DefaultUiScalePercent = 100;
    public const int DefaultPackagePreviewPointerSize = 64;

    public string? Provider { get; init; }
    public int PreviewSize { get; init; } = DefaultPreviewSize;
    public bool UseLargestPreviewSize { get; init; }
    public AppTheme Theme { get; init; } = AppTheme.System;
    public int UiScalePercent { get; init; } = DefaultUiScalePercent;
    public bool CheckForUpdatesOnStartup { get; init; } = true;
    public bool InstallUpdatesAutomatically { get; init; } = true;
    public bool CreatePackagePreview { get; init; } = true;
    public int PackagePreviewPointerSize { get; init; } = DefaultPackagePreviewPointerSize;
    public PreviewThemeChoice PackagePreviewTheme { get; init; } = PreviewThemeChoice.Light;
    public WindowSize? WindowSize { get; init; }
    public double UiScale => UiScalePercent / 100d;
    public PreviewOptions PackagePreview => new(CreatePackagePreview, PackagePreviewPointerSize, PackagePreviewTheme);
}
