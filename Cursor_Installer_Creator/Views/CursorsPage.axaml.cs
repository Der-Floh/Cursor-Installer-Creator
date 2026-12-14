using Avalonia.Controls;

using Cursor_Installer_Creator.ViewModels;

namespace Cursor_Installer_Creator.Views;

public sealed partial class CursorsPage : UserControl
{
    public CursorsPage(CursorInstallerMainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
