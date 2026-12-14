using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Runtime.Versioning;

using Avalonia.Platform.Storage;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Extensions;
using Cursor_Installer_Creator.Repository.CursorRepo;
using Cursor_Installer_Creator.Repository.InfFileRepo;
using Cursor_Installer_Creator.Service.CursorServ;
using Cursor_Installer_Creator.Service.InfServ;
using Cursor_Installer_Creator.Service.NotificationServ;
using Cursor_Installer_Creator.Service.SettingsServ;
using Cursor_Installer_Creator.Service.StorageServ;

namespace Cursor_Installer_Creator.ViewModels;

public sealed partial class CursorListViewModel : ViewModelBase
{
    private const int MaxListedSkippedEntries = 3;
    private const int PlaceholderEntryCount = 17;

    [ObservableProperty]
    public partial InfFile CurrentInfFile { get; set; } = new InfFile();

    [ObservableProperty]
    public partial bool IsLoading { get; set; } = true;

    [ObservableProperty]
    public partial string LoadingText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int PreviewSize { get; set; }

    [ObservableProperty]
    public partial bool UseLargestPreviewSize { get; set; }

    [ObservableProperty]
    public partial string PointerSummary { get; set; } = string.Empty;

    public ObservableCollection<object> GridItems { get; } = [];

    private readonly IStorageService _storageService;
    private readonly INotificationService _notificationService;
    private readonly ICursorRepository _cursorRepository;
    private readonly IInfFileRepository _infFileRepository;
    private readonly IInfService _infService;
    private readonly ICursorService _cursorService;

    private readonly HashSet<InfCursorEntry> _resettingCursors = [];
    private readonly HashSet<InfCursorEntry> _importingCursors = [];

    private static readonly FilePickerFileType _infPickerType = new("INF Files")
    {
        Patterns = ["*.inf"],
        MimeTypes = ["application/inf", "text/plain"]
    };

    private static readonly FilePickerFileType _cursorPickerType = new("Cursor Files")
    {
        Patterns = ["*.cur", "*.ani"],
        MimeTypes = ["image/x-icon", "image/vnd.microsoft.icon", "application/x-navi-animation", "application/octet-stream"]
    };

    public CursorListViewModel(IStorageService storageService, INotificationService notificationService, ICursorRepository cursorRepository, IInfFileRepository infFileRepository, IInfService infService, ICursorService cursorService, ISettingsService settingsService) : base(notificationService)
    {
        _storageService = storageService;
        _notificationService = notificationService;
        _cursorRepository = cursorRepository;
        _infFileRepository = infFileRepository;
        _infService = infService;
        _cursorService = cursorService;

        ApplyPreviewSettings(settingsService.Current);
        settingsService.Changed += (_, settings) => ApplyPreviewSettings(settings);

        CurrentInfFile.Cursors.CollectionChanged += OnCursorsChanged;
        CurrentInfFile.Cursors.AddRange(Enumerable.Range(0, PlaceholderEntryCount).Select(_ => new InfCursorEntry()));
        RebuildGridItems();

        if (OperatingSystem.IsWindows())
        {
            LoadingText = "Reading your current Windows pointers…";
            _ = RunGuardedAsync(LoadWindowsCursorsAsync);
        }
        else
        {
            LoadingText = "Loading the default pointers…";
            _ = RunGuardedAsync(LoadCursorsAsync);
        }
    }

    public bool IsCursorFile(string fileName) => _cursorService.IsValidCursorFile(fileName);

    private void ApplyPreviewSettings(AppSettings settings)
    {
        PreviewSize = settings.PreviewSize;
        UseLargestPreviewSize = settings.UseLargestPreviewSize;
    }

    partial void OnCurrentInfFileChanged(InfFile oldValue, InfFile newValue)
    {
        oldValue.Cursors.CollectionChanged -= OnCursorsChanged;
        newValue.Cursors.CollectionChanged += OnCursorsChanged;
        RebuildGridItems();
    }

    [RelayCommand]
    public Task ImportInfFile() => RunGuardedAsync(async () =>
    {
        if (!_storageService.CanOpenFiles)
            throw new InvalidOperationException("Storage provider does not support opening files.");

        var files = await _storageService.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Pick Cursor Installer (.inf) File",
            AllowMultiple = false,
            FileTypeFilter = [_infPickerType],
            SuggestedFileType = _infPickerType
        });

        if (files is null || files.Count == 0)
            return;

        await ImportInfFileAsync(files[0]);
    }, browserFireAndForget: true);

    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanResetCursor))]
    public Task CursorItemResetCursor(InfCursorEntry entry) => RunGuardedAsync(async () =>
    {
        _resettingCursors.Add(entry);
        CursorItemResetCursorCommand.NotifyCanExecuteChanged();
        try
        {
            var assignment = entry.Assignment
                ?? throw new InvalidOperationException("Cursor does not have an assignment.");

            var defaultCursor = await _cursorRepository.GetDefaultCursorAsync(assignment);
            if (defaultCursor is null)
                return;

            entry.Cursor = defaultCursor;
            entry.IsCustom = false;
            UpdatePointerSummary();
        }
        finally
        {
            _resettingCursors.Remove(entry);
            CursorItemResetCursorCommand.NotifyCanExecuteChanged();
        }
    });

    private bool CanResetCursor(InfCursorEntry entry) => !_resettingCursors.Contains(entry);

    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanImportCursorFile))]
    public Task CursorItemImportCursorFile(InfCursorEntry entry) => RunGuardedAsync(async () =>
    {
        _importingCursors.Add(entry);
        CursorItemImportCursorFileCommand.NotifyCanExecuteChanged();
        try
        {
            if (!_storageService.CanOpenFiles)
                throw new InvalidOperationException("Storage provider does not support opening files.");

            var files = await _storageService.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Pick Cursor File (.cur, .ani)",
                AllowMultiple = false,
                FileTypeFilter = [_cursorPickerType],
                SuggestedFileType = _cursorPickerType
            });

            if (files is null || files.Count == 0)
                return;

            await ReplaceCursorAsync(entry, files[0]);
        }
        finally
        {
            _importingCursors.Remove(entry);
            CursorItemImportCursorFileCommand.NotifyCanExecuteChanged();
        }
    }, browserFireAndForget: true);

    private bool CanImportCursorFile(InfCursorEntry entry) => !_importingCursors.Contains(entry);

    public async Task ReplaceCursorAsync(InfCursorEntry entry, IStorageFile file)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(file);

        if (!IsCursorFile(file.Name))
            throw new InvalidOperationException($"“{file.Name}” is not a .cur or .ani file.");

        var newCursor = await _cursorRepository.GetCursorFromFileAsync(file, entry.Assignment);
        if (newCursor is null)
            return;

        entry.Cursor = newCursor;
        entry.IsCustom = true;
        UpdatePointerSummary();
    }

    public async Task ImportInfFileAsync(IStorageFile file)
    {
        if (!Path.GetExtension(file.Name).Equals(Constants.InfFileExtension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Selected file is not an INF file.");

        var infFile = await _infFileRepository.GetInfFileFromFileAsync(file);
        if (infFile is null)
            return;

        await _infService.LoadCursorsAsync(infFile, file);
        CurrentInfFile = infFile;

        NotifySkippedEntries(infFile);
    }

    [SupportedOSPlatform("windows")]
    private async Task LoadWindowsCursorsAsync()
    {
        IsLoading = true;
        var cursors = await _cursorRepository.GetCurrWindowsCursorsAsync();
        await LoadCursorsAsync(cursors, await GetActiveSchemeDetailsAsync());
    }

    [SupportedOSPlatform("windows")]
    private async Task<InfFile> GetActiveSchemeDetailsAsync()
    {
        if (_cursorRepository.GetCurrWindowsScheme() is not { } scheme)
            return new InfFile();

        var installedInfFile = scheme.Folder is null ? null : await _infFileRepository.FindInstalledInfFileAsync(scheme.Folder, scheme.Name);
        return installedInfFile?.CloneMetadata() ?? new InfFile { SchemeName = scheme.Name };
    }

    private async Task LoadCursorsAsync()
    {
        IsLoading = true;
        var cursors = await _cursorRepository.GetDefaultCursorsAsync();
        await LoadCursorsAsync(cursors, new InfFile());
    }

    private async Task LoadCursorsAsync(IEnumerable<ICursor> cursors, InfFile infFile)
    {
        var filled = await _cursorRepository.AddMissingCursorsAsync(cursors);
        var entries = filled
            .Select(c => new InfCursorEntry { Cursor = c, Assignment = c?.Assignment })
            .OrderBy(x => x.Assignment?.Order);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            infFile.Cursors.AddRange(entries);
            CurrentInfFile = infFile;
            IsLoading = false;
        });
    }

    private void OnCursorsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is not null && e.NewStartingIndex >= 0)
        {
            var index = e.NewStartingIndex;
            foreach (var item in e.NewItems)
            {
                if (item is not null)
                    GridItems.Insert(index++, item);
            }

            UpdatePointerSummary();
            return;
        }

        RebuildGridItems();
    }

    private void RebuildGridItems()
    {
        GridItems.Clear();
        GridItems.AddRange(CurrentInfFile.Cursors);
        GridItems.Add(ImportSchemeTile.Instance);
        UpdatePointerSummary();
    }

    private void UpdatePointerSummary()
    {
        var total = CurrentInfFile.Cursors.Count;
        var custom = CurrentInfFile.Cursors.Count(entry => entry.IsCustom);
        PointerSummary = custom == 0
            ? $"{total} pointers · none replaced yet"
            : $"{custom} of {total} pointers replaced";
    }

    private void NotifySkippedEntries(InfFile infFile)
    {
        if (infFile.SkippedEntries.Count == 0)
            return;

        var listed = string.Join(", ", infFile.SkippedEntries.Take(MaxListedSkippedEntries));
        var remaining = infFile.SkippedEntries.Count - MaxListedSkippedEntries;
        if (remaining > 0)
            listed += $" and {remaining} more";

        _notificationService.ShowWarning("Some entries could not be read", $"Skipped: {listed}.");
    }
}
