using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Service.NotificationServ;
using Cursor_Installer_Creator.Service.SettingsServ;
using Cursor_Installer_Creator.Service.ThemeServ;
using Cursor_Installer_Creator.Service.UpdateServ;

namespace Cursor_Installer_Creator.ViewModels;

public sealed partial class SettingsViewModel : ViewModelBase
{
    public IReadOnlyList<ComboChoice<int>> PreviewSizes { get; } =
    [
        new() { Display = "32 px", Value = 32 },
        new() { Display = "48 px", Value = 48 },
        new() { Display = "64 px", Value = 64 },
        new() { Display = "96 px", Value = 96 },
        new() { Display = "128 px", Value = 128 },
        new() { Display = "256 px", Value = 256 },
    ];

    public IReadOnlyList<ComboChoice<AppTheme>> Themes { get; } =
    [
        new() { Display = "Use system setting", Value = AppTheme.System },
        new() { Display = "Light", Value = AppTheme.Light },
        new() { Display = "Dark", Value = AppTheme.Dark },
    ];

    public IReadOnlyList<ComboChoice<PreviewThemeChoice>> PackagePreviewThemes { get; } =
    [
        new() { Display = "Light", Value = PreviewThemeChoice.Light },
        new() { Display = "Dark", Value = PreviewThemeChoice.Dark },
        new() { Display = "Both", Value = PreviewThemeChoice.Both },
    ];

    public IReadOnlyList<ComboChoice<int>> UiScales { get; } =
    [
        new() { Display = "80%", Value = 80 },
        new() { Display = "90%", Value = 90 },
        new() { Display = "100% (default)", Value = AppSettings.DefaultUiScalePercent },
        new() { Display = "110%", Value = 110 },
        new() { Display = "125%", Value = 125 },
        new() { Display = "150%", Value = 150 },
        new() { Display = "175%", Value = 175 },
        new() { Display = "200%", Value = 200 },
    ];

    public string ProviderPlaceholder { get; } = Constants.DefaultInstallerProvider;
    public Uri RepositoryUri { get; } = new(Constants.GithubRepoUrl);
    public string VersionText { get; } = $"Version {Constants.AppVersion}";
    public bool CanCheckForUpdates => _updateService.IsSupported;
    public bool CanInstallUpdates => _updateService.CanInstallUpdates;
    public string CheckForUpdatesLabel => CheckingForUpdates ? "Checking…" : "Check for updates";

    [ObservableProperty]
    public partial string? Provider { get; set; }

    [ObservableProperty]
    public partial ComboChoice<int>? PreviewSize { get; set; }

    [ObservableProperty]
    public partial bool UseLargestPreviewSize { get; set; }

    [ObservableProperty]
    public partial bool CreatePackagePreview { get; set; }

    [ObservableProperty]
    public partial ComboChoice<int>? PackagePreviewPointerSize { get; set; }

    [ObservableProperty]
    public partial ComboChoice<PreviewThemeChoice>? PackagePreviewTheme { get; set; }

    [ObservableProperty]
    public partial ComboChoice<AppTheme>? Theme { get; set; }

    [ObservableProperty]
    public partial ComboChoice<int>? UiScale { get; set; }

    [ObservableProperty]
    public partial bool CheckForUpdatesOnStartup { get; set; }

    [ObservableProperty]
    public partial bool InstallUpdatesAutomatically { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CheckForUpdatesLabel))]
    public partial bool CheckingForUpdates { get; set; }

    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private readonly IUpdateService _updateService;

    public SettingsViewModel(ISettingsService settingsService, IThemeService themeService, IUpdateService updateService, INotificationService notificationService) : base(notificationService)
    {
        _settingsService = settingsService;
        _themeService = themeService;
        _updateService = updateService;

        var settings = settingsService.Current;
        Provider = settings.Provider;
        PreviewSize = PreviewSizes.FirstOrDefault(choice => choice.Value == settings.PreviewSize) ?? PreviewSizes[0];
        UseLargestPreviewSize = settings.UseLargestPreviewSize;
        CreatePackagePreview = settings.CreatePackagePreview;
        PackagePreviewPointerSize = PreviewSizes.FirstOrDefault(choice => choice.Value == settings.PackagePreviewPointerSize)
            ?? PreviewSizes.First(choice => choice.Value == AppSettings.DefaultPackagePreviewPointerSize);
        PackagePreviewTheme = PackagePreviewThemes.FirstOrDefault(choice => choice.Value == settings.PackagePreviewTheme) ?? PackagePreviewThemes[0];
        Theme = Themes.FirstOrDefault(choice => choice.Value == settings.Theme) ?? Themes[0];
        UiScale = UiScales.FirstOrDefault(choice => choice.Value == settings.UiScalePercent)
            ?? UiScales.First(choice => choice.Value == AppSettings.DefaultUiScalePercent);
        CheckForUpdatesOnStartup = settings.CheckForUpdatesOnStartup;
        InstallUpdatesAutomatically = settings.InstallUpdatesAutomatically;
    }

    partial void OnProviderChanged(string? value)
        => _settingsService.Update(settings => settings with { Provider = value });

    partial void OnPreviewSizeChanged(ComboChoice<int>? value)
    {
        if (value is not null)
            _settingsService.Update(settings => settings with { PreviewSize = value.Value });
    }

    partial void OnUseLargestPreviewSizeChanged(bool value)
        => _settingsService.Update(settings => settings with { UseLargestPreviewSize = value });

    partial void OnCreatePackagePreviewChanged(bool value)
        => _settingsService.Update(settings => settings with { CreatePackagePreview = value });

    partial void OnPackagePreviewPointerSizeChanged(ComboChoice<int>? value)
    {
        if (value is not null)
            _settingsService.Update(settings => settings with { PackagePreviewPointerSize = value.Value });
    }

    partial void OnPackagePreviewThemeChanged(ComboChoice<PreviewThemeChoice>? value)
    {
        if (value is not null)
            _settingsService.Update(settings => settings with { PackagePreviewTheme = value.Value });
    }

    partial void OnThemeChanged(ComboChoice<AppTheme>? value)
    {
        if (value is null)
            return;

        _settingsService.Update(settings => settings with { Theme = value.Value });
        _themeService.Apply(value.Value);
    }

    partial void OnUiScaleChanged(ComboChoice<int>? value)
    {
        if (value is not null)
            _settingsService.Update(settings => settings with { UiScalePercent = value.Value });
    }

    partial void OnCheckForUpdatesOnStartupChanged(bool value)
        => _settingsService.Update(settings => settings with { CheckForUpdatesOnStartup = value });

    partial void OnInstallUpdatesAutomaticallyChanged(bool value)
        => _settingsService.Update(settings => settings with { InstallUpdatesAutomatically = value });

    [RelayCommand]
    public Task CheckForUpdates() => RunGuardedAsync(async () =>
    {
        CheckingForUpdates = true;
        try
        {
            await _updateService.CheckForUpdateAsync(reportWhenUpToDate: true);
        }
        finally
        {
            CheckingForUpdates = false;
        }
    });
}
