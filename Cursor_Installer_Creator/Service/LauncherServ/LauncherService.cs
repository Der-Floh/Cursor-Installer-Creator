using Cursor_Installer_Creator.Service.TopLevelServ;

namespace Cursor_Installer_Creator.Service.LauncherServ;

public sealed class LauncherService(ITopLevelProvider topLevelProvider) : ILauncherService
{
    public async Task OpenUrlAsync(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        var opened = await topLevelProvider.GetTopLevel().Launcher.LaunchUriAsync(new Uri(url));
        if (!opened)
            throw new InvalidOperationException($"Could not open {url}.");
    }
}
