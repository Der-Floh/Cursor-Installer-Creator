using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Extensions;

namespace Cursor_Installer_Creator.Service.UpdateServ;

public sealed class StandaloneAppInstallation : IAppInstallation
{
    private const string NotInstalledMessage = "This copy of the app wasn't installed by its setup, so it can't update itself.";

    public bool CanInstallUpdates => false;
    public Version CurrentVersion { get; } = (typeof(Constants).Assembly.GetName().Version ?? new Version(0, 0, 0)).ToReleaseVersion();
    public string? UpdateAssetName => null;
    public string? UpdateDownloadPath => null;
    public Version? PreparedUpdateVersion => null;

    public Task PrepareUpdateAsync(string releaseFilePath, Version version, CancellationToken cancellationToken = default)
        => throw new NotSupportedException(NotInstalledMessage);

    public void InstallPreparedUpdate(bool restart) => throw new NotSupportedException(NotInstalledMessage);
}
