using CommunityToolkit.Mvvm.ComponentModel;

namespace Cursor_Installer_Creator.Data;

public sealed partial class AppEntry : ObservableObject
{
    [ObservableProperty]
    public partial bool IsEnabled { get; set; }

    [ObservableProperty]
    public partial string? InfoUrl { get; set; }

    [ObservableProperty]
    public partial string? HelpUrl { get; set; }

    [ObservableProperty]
    public partial string? UpdateInfoUrl { get; set; }

    [ObservableProperty]
    public partial string? ReadmeUrl { get; set; }

    [ObservableProperty]
    public partial bool NoModify { get; set; } = true;

    [ObservableProperty]
    public partial bool NoRepair { get; set; } = true;

    [ObservableProperty]
    public partial int? IconAssignmentId { get; set; }

    public AppEntry Clone() => new()
    {
        IsEnabled = IsEnabled,
        InfoUrl = InfoUrl,
        HelpUrl = HelpUrl,
        UpdateInfoUrl = UpdateInfoUrl,
        ReadmeUrl = ReadmeUrl,
        NoModify = NoModify,
        NoRepair = NoRepair,
        IconAssignmentId = IconAssignmentId,
    };
}
