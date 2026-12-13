using System.ComponentModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Repository.CursorAssignmentRepo;
using Cursor_Installer_Creator.Service.NotificationServ;

namespace Cursor_Installer_Creator.ViewModels;

public sealed partial class AppEntryViewModel : ViewModelBase
{
    public MetadataViewModel Metadata { get; }
    public IReadOnlyList<ComboChoice<int>> IconPointers { get; }
    public string EstimatedSizeText { get; } = "Calculated from the package files";

    public AppEntry Entry => _cursorListViewModel.CurrentInfFile.AppEntry;
    public string InstallDate => DateTime.Now.ToString(Constants.InstallDateFormat, CultureInfo.InvariantCulture);
    public string InstallLocation => Layout.DisplayDirectory;
    public string UninstallCommand => $"cmd.exe /c \"{Layout.DisplayDirectory}\\{Constants.UninstallScriptFileName}\"";

    [ObservableProperty]
    public partial ComboChoice<int>? IconPointer { get; set; }

    private readonly CursorListViewModel _cursorListViewModel;

    private InstallLayout Layout => InstallLayout.For(_cursorListViewModel.CurrentInfFile);

    public AppEntryViewModel(MetadataViewModel metadata, CursorListViewModel cursorListViewModel, ICursorAssignmentRepository cursorAssignmentRepository, INotificationService notificationService) : base(notificationService)
    {
        Metadata = metadata;
        _cursorListViewModel = cursorListViewModel;
        IconPointers =
        [
            .. cursorAssignmentRepository.GetAllAssignments()
                .OrderBy(assignment => assignment.Order)
                .Select(assignment => new ComboChoice<int> { Display = assignment.DisplayName ?? assignment.Name ?? assignment.Id.ToString(CultureInfo.InvariantCulture), Value = assignment.Id }),
        ];
        LoadIconPointer();

        cursorListViewModel.PropertyChanged += OnCursorListPropertyChanged;
        metadata.PropertyChanged += OnMetadataPropertyChanged;
    }

    partial void OnIconPointerChanged(ComboChoice<int>? value)
    {
        if (value is not null)
            Entry.IconAssignmentId = value.Value;
    }

    private void OnCursorListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CursorListViewModel.CurrentInfFile))
            return;

        OnPropertyChanged(nameof(Entry));
        LoadIconPointer();
        OnLayoutChanged();
    }

    private void OnMetadataPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MetadataViewModel.SchemeName) or nameof(MetadataViewModel.Scope))
            OnLayoutChanged();
    }

    private void OnLayoutChanged()
    {
        OnPropertyChanged(nameof(InstallLocation));
        OnPropertyChanged(nameof(UninstallCommand));
    }

    private void LoadIconPointer()
        => IconPointer = IconPointers.FirstOrDefault(pointer => pointer.Value == Entry.IconAssignmentId) ?? IconPointers.FirstOrDefault();
}
