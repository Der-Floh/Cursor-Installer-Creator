using System.Collections.ObjectModel;

namespace Cursor_Installer_Creator.Service.NotificationServ;

public interface INotificationService
{
    ReadOnlyObservableCollection<AppNotification> Notifications { get; }
    void ShowInfo(string title, string message, NotificationAction? action = null);
    void ShowSuccess(string title, string message, NotificationAction? action = null);
    void ShowWarning(string title, string message, NotificationAction? action = null);
    void ShowError(string title, string message, NotificationAction? action = null);
    void ShowError(string message);
}
