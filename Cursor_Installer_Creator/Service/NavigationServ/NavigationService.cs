using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.NavigationServ;

public sealed class NavigationService : INavigationService
{
    public AppPage CurrentPage { get; private set; } = AppPage.Cursors;

    public event EventHandler<AppPage>? Navigated;

    public void Navigate(AppPage page)
    {
        if (page == CurrentPage)
            return;

        CurrentPage = page;
        Navigated?.Invoke(this, page);
    }
}
