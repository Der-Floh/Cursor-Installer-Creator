using System.Reflection;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Service.GithubServ;
using Cursor_Installer_Creator.Service.LauncherServ;
using Cursor_Installer_Creator.Service.NotificationServ;

namespace Cursor_Installer_Creator.Service.UpdateServ;

public sealed class UpdateService(IGithubService githubService, INotificationService notificationService, ILauncherService launcherService) : IUpdateService
{
    public bool IsSupported => OperatingSystem.IsWindows();

    public async Task CheckForUpdateAsync(bool reportWhenUpToDate = false)
    {
        if (!IsSupported)
            throw new PlatformNotSupportedException("Update checks are only available in the Windows app.");

        var currentVersion = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
        var hasUpdate = await githubService.HasUpdateAsync(Constants.GithubRepoOwner, Constants.GithubRepoName, currentVersion);

        if (hasUpdate)
        {
            notificationService.ShowInfo(
                "Update available",
                "A new version of Cursor Installer Creator is ready.",
                new NotificationAction("View release", () => _ = launcherService.OpenUrlAsync(Constants.GithubLatestReleaseUrl)));
        }
        else if (reportWhenUpToDate)
        {
            notificationService.ShowSuccess("You're up to date", "This is the latest version of Cursor Installer Creator.");
        }
    }
}
