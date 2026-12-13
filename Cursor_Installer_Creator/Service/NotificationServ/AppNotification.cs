using CommunityToolkit.Mvvm.Input;

using FluentAvalonia.UI.Controls;

namespace Cursor_Installer_Creator.Service.NotificationServ;

public sealed class AppNotification
{
    public required string Title { get; init; }
    public required string Message { get; init; }
    public required FAInfoBarSeverity Severity { get; init; }
    public required IRelayCommand CloseCommand { get; init; }
    public string? ActionLabel { get; init; }
    public IRelayCommand? ActionCommand { get; init; }
    public bool HasAction => ActionCommand is not null;

    public override string ToString() => $"{Severity}: {Title}";
}
