using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Service.NavigationServ;
using Cursor_Installer_Creator.Service.NotificationServ;
using Cursor_Installer_Creator.Service.SettingsServ;
using Cursor_Installer_Creator.Service.TopLevelServ;

using FluentAvalonia.UI.Controls;

namespace Cursor_Installer_Creator.Views;

public sealed partial class CursorInstallerMainContainer : UserControl
{
    private const double CompactWidthThreshold = 640;
    private const string CompactClass = "compact";
    private const string WebClass = "web";

    private readonly Dictionary<AppPage, Control> _pages;
    private readonly INavigationService _navigationService;
    private readonly ISettingsService _settingsService;
    private readonly ITopLevelProvider _topLevelProvider;
    private bool _isSyncingSelection;
    private double _uiScale = 1;

    public CursorInstallerMainContainer(CursorsPage cursorsPage, MetadataPage metadataPage, AppEntryPage appEntryPage, SettingsPage settingsPage, INotificationService notificationService, INavigationService navigationService, ISettingsService settingsService, ITopLevelProvider topLevelProvider)
    {
        InitializeComponent();

        _pages = new Dictionary<AppPage, Control>
        {
            [AppPage.Cursors] = cursorsPage,
            [AppPage.Metadata] = metadataPage,
            [AppPage.AppEntry] = appEntryPage,
            [AppPage.Settings] = settingsPage,
        };
        _navigationService = navigationService;
        _settingsService = settingsService;
        _topLevelProvider = topLevelProvider;

        foreach (var page in _pages.Values)
            PageHost.Children.Add(page);

        Classes.Set(WebClass, OperatingSystem.IsBrowser());
        NotificationHost.ItemsSource = notificationService.Notifications;
        GetWindowsAppLink.NavigateUri = new Uri(Constants.GithubLatestReleaseUrl);

        ApplyUiScale(_settingsService.Current.UiScale);
        ShowPage(_navigationService.CurrentPage);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _navigationService.Navigated += OnNavigated;
        _settingsService.Changed += OnSettingsChanged;
        ApplyUiScale(_settingsService.Current.UiScale);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _navigationService.Navigated -= OnNavigated;
        _settingsService.Changed -= OnSettingsChanged;
    }

    private void UserControl_AttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is not null)
            _topLevelProvider.SetTopLevel(topLevel);

        TitleBarHost.IsVisible = topLevel is not Window || OperatingSystem.IsWindows();
        UpdateLayoutMode(Bounds.Size);
    }

    private void UserControl_SizeChanged(object? sender, SizeChangedEventArgs e)
        => UpdateLayoutMode(e.NewSize);

    private void UpdateLayoutMode(Size size)
    {
        if (size.Width <= 0)
            return;

        var isCompact = size.Width / _uiScale < CompactWidthThreshold;
        Classes.Set(CompactClass, isCompact);
        NavView.IsPaneVisible = !isCompact;
        BottomTabs.IsVisible = isCompact;
        GetWindowsAppLink.IsVisible = OperatingSystem.IsBrowser() && !isCompact;
    }

    private void OnSettingsChanged(object? sender, AppSettings settings) => ApplyUiScale(settings.UiScale);

    private void ApplyUiScale(double scale)
    {
        if (scale <= 0 || scale == _uiScale && ScaleHost.LayoutTransform is not null)
            return;

        _uiScale = scale;
        ScaleHost.LayoutTransform = new ScaleTransform(scale, scale);
        UpdateLayoutMode(Bounds.Size);
    }

    private void OnNavigated(object? sender, AppPage page) => ShowPage(page);

    private void ShowPage(AppPage page)
    {
        foreach (var (pageKey, view) in _pages)
            view.IsVisible = pageKey == page;

        _isSyncingSelection = true;
        try
        {
            NavView.SelectedItem = NavView.MenuItems.Concat(NavView.FooterMenuItems)
                .OfType<FANavigationViewItem>()
                .FirstOrDefault(item => ShowsPage(item, page));

            foreach (var tab in TabStrip.Children.OfType<RadioButton>())
                tab.IsChecked = ShowsPage(tab, page);
        }
        finally
        {
            _isSyncingSelection = false;
        }
    }

    private static bool ShowsPage(Control control, AppPage page) => control.Tag is AppPage target && target == page;

    private void NavView_SelectionChanged(object? sender, FANavigationViewSelectionChangedEventArgs e)
    {
        if (!_isSyncingSelection && e.SelectedItem is FANavigationViewItem { Tag: AppPage page })
            _navigationService.Navigate(page);
    }

    private void Tab_IsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        if (!_isSyncingSelection && sender is RadioButton { IsChecked: true, Tag: AppPage page })
            _navigationService.Navigate(page);
    }
}
