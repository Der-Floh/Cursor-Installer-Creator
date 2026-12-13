using Avalonia.Controls;

using Cursor_Installer_Creator.ViewModels;

namespace Cursor_Installer_Creator.Views;

public sealed partial class MetadataPage : UserControl
{
    public MetadataPage(MetadataViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
