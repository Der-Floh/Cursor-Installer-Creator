namespace Cursor_Installer_Creator.Service.UpdateServ;

/// <summary>
/// The installed copy of this app: its version and, when its installer supports it, the means to replace itself with a newer release.
/// </summary>
public interface IAppInstallation
{
    /// <summary>True when this copy can download and install updates by itself.</summary>
    bool CanInstallUpdates { get; }

    /// <summary>The version of this copy as Major.Minor.Build.</summary>
    Version CurrentVersion { get; }

    /// <summary>The name of the release file that updates this copy, or null when <see cref="CanInstallUpdates"/> is false.</summary>
    string? UpdateAssetName { get; }

    /// <summary>Where the release file is saved while it downloads, or null when <see cref="CanInstallUpdates"/> is false.</summary>
    string? UpdateDownloadPath { get; }

    /// <summary>The version that <see cref="PrepareUpdateAsync"/> made ready to install, or null.</summary>
    Version? PreparedUpdateVersion { get; }

    /// <summary>Turns a downloaded release file into an update that is ready to install.</summary>
    /// <param name="releaseFilePath">The downloaded file named <see cref="UpdateAssetName"/>.</param>
    /// <param name="version">The release version the file must contain.</param>
    /// <param name="cancellationToken">Cancels the preparation.</param>
    Task PrepareUpdateAsync(string releaseFilePath, Version version, CancellationToken cancellationToken = default);

    /// <summary>Starts the installer, which waits for this process to exit before it replaces the app.</summary>
    /// <param name="restart">Start the new version once it is installed.</param>
    void InstallPreparedUpdate(bool restart);
}
