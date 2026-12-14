using Avalonia.Controls;

using Cursor_Installer_Creator.ViewModels;

namespace Cursor_Installer_Creator.Views;

public sealed partial class AppEntryPage : UserControl
{
    public AppEntryPage(AppEntryViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
