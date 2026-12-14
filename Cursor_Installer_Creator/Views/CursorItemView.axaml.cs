using System.ComponentModel;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.ViewModels;

namespace Cursor_Installer_Creator.Views;

public sealed partial class CursorItemView : UserControl
{
    private const string DragOverClass = "dragOver";

    public static readonly StyledProperty<int> PreviewSizeProperty =
        AvaloniaProperty.Register<CursorItemView, int>(nameof(PreviewSize), defaultValue: AppSettings.DefaultPreviewSize);

    public int PreviewSize
    {
        get => GetValue(PreviewSizeProperty);
        set => SetValue(PreviewSizeProperty, value);
    }

    public static readonly StyledProperty<bool> UseLargestPreviewSizeProperty =
        AvaloniaProperty.Register<CursorItemView, bool>(nameof(UseLargestPreviewSize));

    public bool UseLargestPreviewSize
    {
        get => GetValue(UseLargestPreviewSizeProperty);
        set => SetValue(UseLargestPreviewSizeProperty, value);
    }

    private readonly BitmapAnimation _previewAnimation;
    private readonly TranslateTransform _previewTransform = new();
    private OverlayLayer? _overlayLayer;
    private InfCursorEntry? _currentEntry;
    private bool _previewVisible;
    private int _largestImageSize;

    public CursorItemView()
    {
        InitializeComponent();

        _previewAnimation = new BitmapAnimation
        {
            Width = PreviewSize,
            Height = PreviewSize,
            IsHitTestVisible = false,
            IsVisible = false,
            ClipToBounds = false,
            RenderTransform = _previewTransform,
            ApplyHotspotOffset = true,
        };
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PreviewSizeProperty)
            ApplyPreviewSize();
        else if (change.Property == UseLargestPreviewSizeProperty)
            RefreshLargestImageSize();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _overlayLayer = OverlayLayer.GetOverlayLayer(this);
        if (_overlayLayer is not null && !_overlayLayer.Children.Contains(_previewAnimation))
            _overlayLayer.Children.Add(_previewAnimation);

        TrackEntry(DataContext as InfCursorEntry);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        HidePreview();
        _overlayLayer?.Children.Remove(_previewAnimation);
        _overlayLayer = null;

        TrackEntry(null);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (this.IsAttachedToVisualTree())
            TrackEntry(DataContext as InfCursorEntry);
    }

    private void TrackEntry(InfCursorEntry? entry)
    {
        _currentEntry?.PropertyChanged -= OnEntryPropertyChanged;
        _currentEntry = entry;
        _currentEntry?.PropertyChanged += OnEntryPropertyChanged;
        ShowEntryCursor();
    }

    private void OnEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InfCursorEntry.Cursor))
            ShowEntryCursor();
    }

    private void ShowEntryCursor()
    {
        _previewAnimation.ICursor = _currentEntry?.Cursor;
        RefreshLargestImageSize();
    }

    private void RefreshLargestImageSize()
    {
        _largestImageSize = 0;
        ApplyPreviewSize();

        if (UseLargestPreviewSize && _currentEntry?.Cursor is { } cursor && FindListViewModel() is { } viewModel)
            _ = viewModel.RunGuardedAsync(() => LoadLargestImageSizeAsync(cursor));
    }

    private async Task LoadLargestImageSizeAsync(ICursor cursor)
    {
        var size = await cursor.GetLargestImageSizeAsync();
        if (!UseLargestPreviewSize || cursor != _currentEntry?.Cursor)
            return;

        _largestImageSize = size;
        ApplyPreviewSize();
    }

    private void ApplyPreviewSize()
    {
        var size = UseLargestPreviewSize && _largestImageSize > 0 ? _largestImageSize : PreviewSize;
        _previewAnimation.Width = size;
        _previewAnimation.Height = size;
    }

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        if (_currentEntry?.Cursor is null)
            return;

        UpdateOverlayPosition(e);
        _previewVisible = true;
        PreviewArea.Cursor = new Cursor(StandardCursorType.None);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_previewVisible)
            return;

        UpdateOverlayPosition(e);
        _previewAnimation.IsVisible = true;
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
        => HidePreview();

    private void UpdateOverlayPosition(PointerEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var pt = e.GetPosition(topLevel);
        _previewTransform.X = pt.X;
        _previewTransform.Y = pt.Y;
    }

    private void HidePreview()
    {
        _previewAnimation.IsVisible = false;
        _previewVisible = false;
        PreviewArea.Cursor = Cursor.Default;
        // Keep ICursor intact to preserve the frame cache and hotspot for the next hover.
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        if (IsValidCursorDrop(e))
            CardHost.Classes.Set(DragOverClass, true);
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
        => CardHost.Classes.Set(DragOverClass, false);

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = IsValidCursorDrop(e)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        CardHost.Classes.Set(DragOverClass, false);

        var file = GetSingleAcceptedFile(e);
        if (file is null || DataContext is not InfCursorEntry entry || FindListViewModel() is not { } viewModel)
            return;

        await viewModel.RunGuardedAsync(() => viewModel.ReplaceCursorAsync(entry, file));
    }

    private CursorListViewModel? FindListViewModel()
        => this.FindAncestorOfType<ItemsControl>()?.DataContext as CursorListViewModel;

    private bool IsValidCursorDrop(DragEventArgs e)
        => OperatingSystem.IsBrowser()
            ? e.DataTransfer.Formats.Contains(DataFormat.File)
            : GetSingleAcceptedFile(e) is not null;

    private IStorageFile? GetSingleAcceptedFile(DragEventArgs e)
    {
        if (!e.DataTransfer.Formats.Contains(DataFormat.File))
            return null;

        var file = e.DataTransfer.TryGetFiles()?.OfType<IStorageFile>().FirstOrDefault();
        return file is not null && FindListViewModel()?.IsCursorFile(file.Name) == true
            ? file
            : null;
    }
}
