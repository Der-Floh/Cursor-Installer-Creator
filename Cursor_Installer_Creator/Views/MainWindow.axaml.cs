using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Service.SettingsServ;
using Cursor_Installer_Creator.Views.Interop;

using FluentAvalonia.UI.Windowing;

namespace Cursor_Installer_Creator.Views;

public sealed partial class MainWindow : FAAppWindow
{
    private const double TitleBarHeight = 48;
    private static readonly Uri WindowIconUri = new("avares://Cursor_Installer_Creator/Assets/icon.ico");

    private readonly ISettingsService _settingsService;
    private Size _restoredSize;
    private bool _isMaximized;

    public MainWindow(CursorInstallerMainContainer container, ISettingsService settingsService)
    {
        InitializeComponent();

        _settingsService = settingsService;
        ((Window)this).Icon = new WindowIcon(AssetLoader.Open(WindowIconUri));
        TitleBar.ExtendsContentIntoTitleBar = true;
        ApplyTitleBarHeight(_settingsService.Current.UiScale);
        RestoreWindowSize(_settingsService.Current.WindowSize);
        Content = container;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _settingsService.Changed += OnSettingsChanged;
        Resized += OnResized;

        if (_restoredSize == default)
            _restoredSize = ClientSize;

        if (OperatingSystem.IsWindows())
            CaptionButtonHandCursor.Attach(this);

        if (IsWindows11)
            UseMicaBackdrop();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel)
            return;

        SaveWindowSize();

        if (OperatingSystem.IsWindows())
            CaptionButtonHandCursor.Detach(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        Resized -= OnResized;
        _settingsService.Changed -= OnSettingsChanged;
        base.OnClosed(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && change.GetNewValue<WindowState>() is var state and not WindowState.Minimized)
            _isMaximized = state == WindowState.Maximized;
    }

    private void OnSettingsChanged(object? sender, AppSettings settings) => ApplyTitleBarHeight(settings.UiScale);

    private void OnResized(object? sender, WindowResizedEventArgs e)
    {
        if (e.Reason == WindowResizeReason.User && WindowState == WindowState.Normal)
            _restoredSize = e.ClientSize;
    }

    private void ApplyTitleBarHeight(double uiScale)
    {
        var height = TitleBarHeight * uiScale;
        TitleBar.Height = height;
        ExtendClientAreaTitleBarHeightHint = height;
    }

    private void RestoreWindowSize(WindowSize? windowSize)
    {
        if (windowSize is null)
            return;

        _restoredSize = FitToWorkingArea(new Size(windowSize.Width, windowSize.Height));
        Width = _restoredSize.Width;
        Height = _restoredSize.Height;

        if (windowSize.IsMaximized)
            WindowState = WindowState.Maximized;
    }

    private Size FitToWorkingArea(Size size)
    {
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } screen)
            return size;

        var workingArea = screen.WorkingArea.ToRect(screen.Scaling).Size;
        return new Size(Math.Min(size.Width, workingArea.Width), Math.Min(size.Height, workingArea.Height));
    }

    private void SaveWindowSize()
    {
        if (_restoredSize.Width <= 0 || _restoredSize.Height <= 0)
            return;

        var windowSize = new WindowSize(Math.Round(_restoredSize.Width), Math.Round(_restoredSize.Height), _isMaximized);
        _settingsService.Update(settings => settings with { WindowSize = windowSize });
    }

    private void UseMicaBackdrop()
    {
        TitleBar.BackgroundColor = Colors.Transparent;
        TitleBar.InactiveBackgroundColor = Colors.Transparent;
        TitleBar.ButtonBackgroundColor = Colors.Transparent;
        TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Mica];
    }
}
