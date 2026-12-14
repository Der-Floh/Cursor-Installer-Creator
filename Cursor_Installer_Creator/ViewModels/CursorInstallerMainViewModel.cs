using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Repository.InfFileRepo;
using Cursor_Installer_Creator.Service.InfServ;
using Cursor_Installer_Creator.Service.NotificationServ;
using Cursor_Installer_Creator.Service.SettingsServ;
using Cursor_Installer_Creator.Service.StorageServ;
using Cursor_Installer_Creator.Service.UpdateServ;

namespace Cursor_Installer_Creator.ViewModels;

public sealed partial class CursorInstallerMainViewModel : ViewModelBase
{
    private static readonly TimeSpan StartupUpdateCheckDelay = TimeSpan.FromSeconds(1);

    public bool CanInstall { get; } = OperatingSystem.IsWindows();
    public string PageDescription { get; } = OperatingSystem.IsWindows()
        ? "Assign a .cur or .ani file to each pointer, then export the package or install it on this PC."
        : "Assign a .cur or .ani file to each pointer, then export the package.";
    public string InstallButtonLabel => InstallingCursor ? "Cancel" : "Install on this PC";
    public string ExportButtonLabel => ExportingPackage ? "Exporting…" : "Export package";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InstallButtonLabel))]
    public partial bool InstallingCursor { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExportButtonLabel))]
    public partial bool ExportingPackage { get; set; }

    public CursorListViewModel CursorListViewModel { get; }
    public MetadataViewModel Metadata { get; }

    private readonly IInfFileRepository _infFileRepository;
    private readonly IInfService _infService;
    private readonly IStorageService _storageService;
    private readonly INotificationService _notificationService;
    private readonly ISettingsService _settingsService;
    private readonly IUpdateService _updateService;

    private CancellationTokenSource? _installCts;

    public CursorInstallerMainViewModel(IInfFileRepository infFileRepository, IInfService infService, IStorageService storageService, INotificationService notificationService, ISettingsService settingsService, IUpdateService updateService, CursorListViewModel cursorListViewModel, MetadataViewModel metadata) : base(notificationService)
    {
        _infFileRepository = infFileRepository;
        _infService = infService;
        _storageService = storageService;
        _notificationService = notificationService;
        _settingsService = settingsService;
        _updateService = updateService;
        CursorListViewModel = cursorListViewModel;
        Metadata = metadata;

        if (_updateService.IsSupported && settingsService.Current.CheckForUpdatesOnStartup)
            _ = RunGuardedAsync(CheckForUpdateOnStartupAsync);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    public Task InstallCursor() => RunGuardedAsync(async () =>
    {
        if (InstallingCursor)
        {
            _installCts?.Cancel();
            return;
        }

        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Only Windows supports directly installing cursors.");

        var package = Metadata.CreateExportPackage();

        using var cts = new CancellationTokenSource();
        _installCts = cts;
        InstallingCursor = true;
        try
        {
            await _infService.InstallCursorPackage(package, cts.Token);
            _notificationService.ShowSuccess("Scheme installed", package.SwitchToScheme
                ? $"Windows now uses “{package.SchemeName}”."
                : $"“{package.SchemeName}” is now listed in Mouse settings.");
        }
        catch (OperationCanceledException)
        {
            _notificationService.ShowInfo("Installation canceled", "Your pointers were not changed.");
        }
        finally
        {
            _installCts = null;
            InstallingCursor = false;
        }
    });

    [RelayCommand]
    public Task ExportPackage(CursorPackageExportTypes packageType) => RunGuardedAsync(async () =>
    {
        var package = Metadata.CreateExportPackage();

        ExportingPackage = true;
        try
        {
            var folders = await _storageService.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Select Folder for Package Export",
                AllowMultiple = false,
            });

            if (folders is null || folders.Count == 0)
                return;

            var folder = folders[0];

            switch (packageType)
            {
                case CursorPackageExportTypes.Folder:
                    await _infFileRepository.WriteInfPackageAsync(package, folder, _settingsService.Current.PackagePreview);
                    break;
                case CursorPackageExportTypes.Zip:
                    await _infFileRepository.WriteInfPackageAsync(package, folder, _settingsService.Current.PackagePreview, archive: true);
                    break;
                case CursorPackageExportTypes.Installer:
                    await _infFileRepository.WriteInfPackageInstallerAsync(package, folder);
                    break;
                case CursorPackageExportTypes.Setup:
                    await _infFileRepository.WriteInfPackageSetupAsync(package, folder);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported package type: {packageType}");
            }

            _notificationService.ShowSuccess("Package created", $"“{package.SchemeName}” was exported as {DescribePackageType(packageType)}.");
        }
        finally
        {
            ExportingPackage = false;
        }
    }, browserFireAndForget: true);

    private static string DescribePackageType(CursorPackageExportTypes packageType) => packageType switch
    {
        CursorPackageExportTypes.Folder => "a folder",
        CursorPackageExportTypes.Zip => "a ZIP archive",
        CursorPackageExportTypes.Installer => "an installer",
        CursorPackageExportTypes.Setup => "a setup program",
        _ => throw new NotSupportedException($"Unsupported package type: {packageType}"),
    };

    private async Task CheckForUpdateOnStartupAsync()
    {
        await Task.Delay(StartupUpdateCheckDelay);
        await _updateService.CheckForUpdateAsync();
    }
}
