using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Service.NavigationServ;
using Cursor_Installer_Creator.Service.NotificationServ;
using Cursor_Installer_Creator.Service.SettingsServ;

namespace Cursor_Installer_Creator.ViewModels;

public sealed partial class MetadataViewModel : ViewModelBase
{
    public IReadOnlyList<ComboChoice<InfSignature>> Signatures { get; } =
    [
        new() { Display = Constants.ChicagoSignature, Value = InfSignature.Chicago },
        new() { Display = Constants.WindowsNtSignature, Value = InfSignature.WindowsNt },
    ];

    public IReadOnlyList<ComboChoice<InstallScopeChoice>> Scopes { get; } =
    [
        new() { Display = "Current user", Value = InstallScopeChoice.CurrentUser },
        new() { Display = "All users", Value = InstallScopeChoice.AllUsers },
        new() { Display = "Ask during setup", Value = InstallScopeChoice.AskDuringSetup },
    ];

    public string SchemeNamePlaceholder { get; } = Constants.DefaultInstallerSchemeName;
    public string DriverVersionPlaceholder { get; } = Constants.DefaultDriverVersion;

    [ObservableProperty]
    public partial string ProviderPlaceholder { get; set; }

    [ObservableProperty]
    public partial bool HasSchemeNameError { get; set; }

    [ObservableProperty]
    public partial ComboChoice<InfSignature>? Signature { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InstallsForAllUsers))]
    [NotifyPropertyChangedFor(nameof(InstallToolTip))]
    public partial ComboChoice<InstallScopeChoice>? Scope { get; set; }

    public bool InstallsForAllUsers => Scope?.Value == InstallScopeChoice.AllUsers;

    public string InstallToolTip
    {
        get
        {
            var audience = InstallsForAllUsers ? "all users" : "your user account";
            var effect = SwitchToScheme ? "applies the scheme" : "adds the scheme to Mouse settings";
            var approval = InstallsForAllUsers ? " Windows asks for administrator approval." : string.Empty;
            return $"Installs the pointers for {audience} and {effect}.{approval}";
        }
    }

    [ObservableProperty]
    public partial string? DriverVersion { get; set; }

    [ObservableProperty]
    public partial bool HasDriverVersionError { get; set; }

    public string? SchemeName
    {
        get => InfFile.SchemeName;
        set
        {
            if (InfFile.SchemeName == value)
                return;

            InfFile.SchemeName = value;
            HasSchemeNameError = false;
            OnPropertyChanged();
        }
    }

    public string? Provider
    {
        get => InfFile.Provider;
        set
        {
            if (InfFile.Provider == value)
                return;

            InfFile.Provider = value;
            OnPropertyChanged();
        }
    }

    public string? Description
    {
        get => InfFile.Description;
        set => SetProperty(InfFile.Description, value, InfFile, static (file, text) => file.Description = text);
    }

    public string? Artist
    {
        get => InfFile.Artist;
        set => SetProperty(InfFile.Artist, value, InfFile, static (file, text) => file.Artist = text);
    }

    public string? License
    {
        get => InfFile.License;
        set => SetProperty(InfFile.License, value, InfFile, static (file, text) => file.License = text);
    }

    public bool SwitchToScheme
    {
        get => InfFile.SwitchToScheme;
        set
        {
            if (SetProperty(InfFile.SwitchToScheme, value, InfFile, static (file, enabled) => file.SwitchToScheme = enabled))
                OnPropertyChanged(nameof(InstallToolTip));
        }
    }

    private readonly CursorListViewModel _cursorListViewModel;
    private readonly ISettingsService _settingsService;
    private readonly INavigationService _navigationService;

    private InfFile InfFile => _cursorListViewModel.CurrentInfFile;

    public MetadataViewModel(CursorListViewModel cursorListViewModel, ISettingsService settingsService, INavigationService navigationService, INotificationService notificationService) : base(notificationService)
    {
        _cursorListViewModel = cursorListViewModel;
        _settingsService = settingsService;
        _navigationService = navigationService;

        ProviderPlaceholder = GetProviderPlaceholder(settingsService.Current);
        LoadFromInfFile();

        cursorListViewModel.PropertyChanged += OnCursorListPropertyChanged;
        settingsService.Changed += (_, settings) => ProviderPlaceholder = GetProviderPlaceholder(settings);
    }

    public InfFile CreateExportPackage()
    {
        HasSchemeNameError = string.IsNullOrWhiteSpace(SchemeName);

        var provider = string.IsNullOrWhiteSpace(Provider) ? _settingsService.Current.Provider : Provider;
        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new ActionableException(
                "Provider missing",
                "Add a provider in Settings or on the Metadata page, then try again.",
                new NotificationAction("Open Settings", () => _navigationService.Navigate(AppPage.Settings)));
        }

        if (HasSchemeNameError)
            throw new InvalidOperationException("Give the scheme a name, then try again.");

        if (HasDriverVersionError)
        {
            throw new ActionableException(
                "Version invalid",
                "Fix the version on the Metadata page, then try again.",
                new NotificationAction("Open Metadata", () => _navigationService.Navigate(AppPage.Metadata)));
        }

        return InfFile.WithProvider(provider.Trim());
    }

    partial void OnSignatureChanged(ComboChoice<InfSignature>? value)
    {
        if (value is not null)
            InfFile.Signature = value.Value;
    }

    partial void OnScopeChanged(ComboChoice<InstallScopeChoice>? value)
    {
        if (value is null)
            return;

        InfFile.Scope = value.Value == InstallScopeChoice.AllUsers ? InstallScope.AllUsers : InstallScope.CurrentUser;
        InfFile.AskForInstallScope = value.Value == InstallScopeChoice.AskDuringSetup;
    }

    partial void OnDriverVersionChanged(string? value)
    {
        HasDriverVersionError = !TryParseDriverVersion(value, out var version);
        if (!HasDriverVersionError)
            InfFile.DriverVer = version;
    }

    private void OnCursorListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CursorListViewModel.CurrentInfFile))
            LoadFromInfFile();
    }

    private void LoadFromInfFile()
    {
        HasSchemeNameError = false;
        OnPropertyChanged(nameof(SchemeName));
        OnPropertyChanged(nameof(Provider));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(Artist));
        OnPropertyChanged(nameof(License));
        OnPropertyChanged(nameof(SwitchToScheme));
        OnPropertyChanged(nameof(InstallToolTip));
        Signature = Signatures.First(choice => choice.Value == InfFile.Signature);
        Scope = Scopes.First(choice => choice.Value == GetScopeChoice(InfFile));
        DriverVersion = InfFile.DriverVer?.ToString();
    }

    private static InstallScopeChoice GetScopeChoice(InfFile infFile)
    {
        if (infFile.AskForInstallScope)
            return InstallScopeChoice.AskDuringSetup;

        return infFile.Scope == InstallScope.AllUsers ? InstallScopeChoice.AllUsers : InstallScopeChoice.CurrentUser;
    }

    private static string GetProviderPlaceholder(AppSettings settings)
        => string.IsNullOrWhiteSpace(settings.Provider) ? Constants.DefaultInstallerProvider : settings.Provider;

    private static bool TryParseDriverVersion(string? text, out Version? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(text))
            return true;

        return Version.TryParse(text.Trim(), out version)
            && new[] { version.Major, version.Minor, version.Build, version.Revision }.All(part => part <= ushort.MaxValue);
    }
}
