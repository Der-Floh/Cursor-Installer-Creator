using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.NavigationServ;

public interface INavigationService
{
    AppPage CurrentPage { get; }
    event EventHandler<AppPage>? Navigated;
    void Navigate(AppPage page);
}
