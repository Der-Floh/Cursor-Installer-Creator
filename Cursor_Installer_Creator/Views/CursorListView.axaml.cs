using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.ViewModels;

namespace Cursor_Installer_Creator.Views;

public sealed partial class CursorListView : UserControl
{
    private const string DragOverClass = "dragOver";

    public CursorListView()
    {
        InitializeComponent();
    }

    private void ImportTile_DragEnter(object? sender, DragEventArgs e)
    {
        if (sender is Panel tile && IsValidInfDrop(e))
            tile.Classes.Set(DragOverClass, true);
    }

    private void ImportTile_DragLeave(object? sender, DragEventArgs e)
    {
        if (sender is Panel tile)
            tile.Classes.Set(DragOverClass, false);
    }

    private void ImportTile_DragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = IsValidInfDrop(e)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private async void ImportTile_Drop(object? sender, DragEventArgs e)
    {
        if (sender is Panel tile)
            tile.Classes.Set(DragOverClass, false);

        var file = GetSingleInfFile(e);
        if (file is null || DataContext is not CursorListViewModel viewModel)
            return;

        await viewModel.RunGuardedAsync(() => viewModel.ImportInfFileAsync(file));
    }

    private static bool IsValidInfDrop(DragEventArgs e)
        => OperatingSystem.IsBrowser()
            ? e.DataTransfer.Formats.Contains(DataFormat.File)
            : GetSingleInfFile(e) is not null;

    private static IStorageFile? GetSingleInfFile(DragEventArgs e)
    {
        if (!e.DataTransfer.Formats.Contains(DataFormat.File))
            return null;

        var file = e.DataTransfer.TryGetFiles()?.OfType<IStorageFile>().FirstOrDefault();
        return file is not null && Path.GetExtension(file.Name).Equals(Constants.InfFileExtension, StringComparison.OrdinalIgnoreCase)
            ? file
            : null;
    }
}
