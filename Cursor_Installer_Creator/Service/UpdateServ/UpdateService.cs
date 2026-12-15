using System.ComponentModel;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Service.GithubServ;
using Cursor_Installer_Creator.Service.LauncherServ;
using Cursor_Installer_Creator.Service.LifetimeServ;
using Cursor_Installer_Creator.Service.NotificationServ;
using Cursor_Installer_Creator.Service.SettingsServ;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Service.UpdateServ;

public sealed class UpdateService : IUpdateService
{
    private readonly IGithubService _githubService;
    private readonly IAppInstallation _installation;
    private readonly ISettingsService _settingsService;
    private readonly INotificationService _notificationService;
    private readonly ILauncherService _launcherService;
    private readonly IAppLifetimeService _lifetimeService;
    private readonly ILogger<UpdateService> _logger;
    private readonly SemaphoreSlim _checkGate = new(1, 1);
    private bool _restartAfterInstall;

    public UpdateService(IGithubService githubService, IAppInstallation installation, ISettingsService settingsService, INotificationService notificationService, ILauncherService launcherService, IAppLifetimeService lifetimeService, ILogger<UpdateService> logger)
    {
        _githubService = githubService;
        _installation = installation;
        _settingsService = settingsService;
        _notificationService = notificationService;
        _launcherService = launcherService;
        _lifetimeService = lifetimeService;
        _logger = logger;

        _lifetimeService.Exiting += OnAppExiting;
    }

    public bool IsSupported => OperatingSystem.IsWindows();
    public bool CanInstallUpdates => IsSupported && _installation.CanInstallUpdates;

    public async Task CheckForUpdateAsync(bool reportWhenUpToDate = false, CancellationToken cancellationToken = default)
    {
        if (!IsSupported)
            throw new PlatformNotSupportedException("Update checks are only available in the Windows app.");

        await _checkGate.WaitAsync(cancellationToken);
        try
        {
            await CheckAndPrepareUpdateAsync(reportWhenUpToDate, cancellationToken);
        }
        finally
        {
            _checkGate.Release();
        }
    }

    private async Task CheckAndPrepareUpdateAsync(bool reportWhenUpToDate, CancellationToken cancellationToken)
    {
        var release = await _githubService.GetLatestReleaseAsync(Constants.GithubRepoOwner, Constants.GithubRepoName, cancellationToken);
        if (release.Version <= _installation.CurrentVersion)
        {
            if (reportWhenUpToDate)
                _notificationService.ShowSuccess("You're up to date", "This is the latest version of Cursor Installer Creator.");
            return;
        }

        if (release.Version == _installation.PreparedUpdateVersion)
        {
            ShowReadyToInstall(release.Version);
            return;
        }

        if (FindInstallableAsset(release) is not { } asset)
        {
            _notificationService.ShowInfo("Update available", $"Cursor Installer Creator {release.Version} is available.", CreateViewReleaseAction());
            return;
        }

        await DownloadAndPrepareAsync(release.Version, asset, cancellationToken);
        ShowReadyToInstall(release.Version);
    }

    private ReleaseAsset? FindInstallableAsset(AppRelease release)
    {
        if (!_settingsService.Current.InstallUpdatesAutomatically || _installation.UpdateAssetName is not { } assetName)
            return null;

        return release.Assets.FirstOrDefault(asset => asset.Sha256 is not null && string.Equals(asset.Name, assetName, StringComparison.OrdinalIgnoreCase));
    }

    private async Task DownloadAndPrepareAsync(Version version, ReleaseAsset asset, CancellationToken cancellationToken)
    {
        var downloadPath = _installation.UpdateDownloadPath
            ?? throw new InvalidOperationException("This copy of the app can't download updates.");
        try
        {
            await _githubService.DownloadAssetAsync(asset, downloadPath, cancellationToken);
            await _installation.PrepareUpdateAsync(downloadPath, version, cancellationToken);
            _logger.LogInformation("Update {Version} is ready to install", version);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or TimeoutException)
        {
            throw new ActionableException("Couldn't download the update", $"Cursor Installer Creator {version} is available on GitHub. {ex.Message}", CreateViewReleaseAction());
        }
        finally
        {
            DeleteDownload(downloadPath);
        }
    }

    private void DeleteDownload(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Couldn't delete the update download {Path}", path);
        }
    }

    private void ShowReadyToInstall(Version version)
        => _notificationService.ShowSuccess(
            "Update ready",
            $"Cursor Installer Creator {version} will be installed when you close the app.",
            new NotificationAction("Restart now", RestartToInstall));

    private NotificationAction CreateViewReleaseAction()
        => new("View release", () => _ = _launcherService.OpenUrlAsync(Constants.GithubLatestReleaseUrl));

    private void RestartToInstall()
    {
        _restartAfterInstall = true;
        _lifetimeService.Shutdown();
    }

    private void OnAppExiting(object? sender, EventArgs e)
    {
        if (_installation.PreparedUpdateVersion is not { } version)
            return;

        try
        {
            _installation.InstallPreparedUpdate(_restartAfterInstall);
            _logger.LogInformation("Installing update {Version} after exit, restart={Restart}", version, _restartAfterInstall);
        }
        catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException)
        {
            _logger.LogError(ex, "Couldn't start the installer for update {Version}; it installs on the next start instead", version);
        }
    }
}
