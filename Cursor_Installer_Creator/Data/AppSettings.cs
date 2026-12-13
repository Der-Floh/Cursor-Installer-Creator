namespace Cursor_Installer_Creator.Data;

public sealed record AppSettings
{
    public const int DefaultPreviewSize = 32;
    public const int DefaultUiScalePercent = 100;

    public string? Provider { get; init; }
    public int PreviewSize { get; init; } = DefaultPreviewSize;
    public bool UseLargestPreviewSize { get; init; }
    public AppTheme Theme { get; init; } = AppTheme.System;
    public int UiScalePercent { get; init; } = DefaultUiScalePercent;
    public bool CheckForUpdatesOnStartup { get; init; } = true;
    public WindowSize? WindowSize { get; init; }
    public double UiScale => UiScalePercent / 100d;
}
