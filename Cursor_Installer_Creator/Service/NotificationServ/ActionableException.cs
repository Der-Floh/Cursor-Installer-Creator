namespace Cursor_Installer_Creator.Service.NotificationServ;

public sealed class ActionableException(string title, string message, NotificationAction action) : Exception(message)
{
    public string Title { get; } = title;
    public NotificationAction Action { get; } = action;
}
