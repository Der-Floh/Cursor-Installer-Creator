using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.GithubServ;

public interface IGithubService
{
    Task<AppRelease> GetLatestReleaseAsync(string repoOwner, string repoName, CancellationToken cancellationToken = default);
    Task DownloadAssetAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default);
}
