using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Repository.CursorAssignmentRepo;
using Cursor_Installer_Creator.Repository.CursorRepo;
using Cursor_Installer_Creator.Repository.InfFileRepo;
using Cursor_Installer_Creator.Repository.SettingsRepo;
using Cursor_Installer_Creator.Repository.SetupProgramRepo;
using Cursor_Installer_Creator.Service.CursorServ;
using Cursor_Installer_Creator.Service.EncodingServ;
using Cursor_Installer_Creator.Service.GithubServ;
using Cursor_Installer_Creator.Service.InfServ;
using Cursor_Installer_Creator.Service.LauncherServ;
using Cursor_Installer_Creator.Service.LifetimeServ;
using Cursor_Installer_Creator.Service.NavigationServ;
using Cursor_Installer_Creator.Service.NotificationServ;
using Cursor_Installer_Creator.Service.PreviewServ;
using Cursor_Installer_Creator.Service.SettingsServ;
using Cursor_Installer_Creator.Service.StorageServ;
using Cursor_Installer_Creator.Service.SystemCursorServ;
using Cursor_Installer_Creator.Service.ThemeServ;
using Cursor_Installer_Creator.Service.TopLevelServ;
using Cursor_Installer_Creator.Service.UpdateServ;
using Cursor_Installer_Creator.ViewModels;
using Cursor_Installer_Creator.Views;

using FluentAvalonia.Styling;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator;

public sealed partial class App : Application
{
    private readonly Action<IServiceCollection>? _configurePlatformServices;

    public App() { }

    public App(Action<IServiceCollection> configurePlatformServices)
    {
        ArgumentNullException.ThrowIfNull(configurePlatformServices);
        _configurePlatformServices = configurePlatformServices;
    }

    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        if (OperatingSystem.IsBrowser())
            UseWindowsDefaultAccentColor();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services, ApplicationLifetime);
        _configurePlatformServices?.Invoke(services);
        Services = services.BuildServiceProvider();

        SetupGlobalExceptionHandlers();
        ApplySavedTheme();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindow = Services.GetRequiredService<MainWindow>();
            desktop.MainWindow = mainWindow;
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime)
        {
            singleViewFactoryApplicationLifetime.MainViewFactory = () => Services.GetRequiredService<CursorInstallerMainContainer>();
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = Services.GetRequiredService<CursorInstallerMainContainer>();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void UseWindowsDefaultAccentColor()
    {
        var fluentTheme = Styles.OfType<FluentAvaloniaTheme>().FirstOrDefault();
        fluentTheme?.CustomAccentColor = Color.Parse(Constants.WindowsDefaultAccentColor);
    }

    private static void ApplySavedTheme()
    {
        var theme = Services.GetRequiredService<ISettingsService>().Current.Theme;
        Services.GetRequiredService<IThemeService>().Apply(theme);
    }

    private static void SetupGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                Services.GetService<INotificationService>()?.ShowError(ex.Message);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Services.GetService<INotificationService>()?.ShowError(e.Exception.InnerException?.Message ?? e.Exception.Message);
            e.SetObserved();
        };
    }

    private static void ConfigureServices(IServiceCollection services, IApplicationLifetime? lifetime)
    {
#if DEBUG
        var minLevel = LogLevel.Debug;
#else
        var minLevel = LogLevel.Warning;
#endif
        services.AddLogging(builder =>
        {
            // AddConsole() uses a background thread queue which throws PlatformNotSupportedException
            // in single-threaded WASM. Use a simple synchronous console logger for Browser instead.
            if (OperatingSystem.IsBrowser())
                builder.AddProvider(new SyncConsoleLoggerProvider());
            else
                builder.AddConsole();

            builder.SetMinimumLevel(minLevel);
        });

        // repositories
        services.AddSingleton<ICursorAssignmentRepository, CursorAssignmentRepository>();
        services.AddSingleton<ICursorRepository, CursorRepository>();
        services.AddSingleton<IInfFileRepository, InfFileRepository>();
        services.AddSingleton<ISettingsRepository, FileSettingsRepository>();
        services.AddSingleton<ISetupProgramRepository, SetupProgramRepository>();

        // services
        services.AddSingleton<ICursorService, CursorService>();
        services.AddSingleton<IInfService, InfService>();
        services.AddSingleton<ISystemCursorService, SystemCursorService>();
        services.AddSingleton<IInfParserService, InfParserService>();
        services.AddSingleton<ISchemePreviewService, SchemePreviewService>();
        services.AddSingleton<IAnsiEncodingService, Windows1252EncodingService>();
        services.AddSingleton<IGithubService, GithubService>();
        services.AddSingleton<ITopLevelProvider, TopLevelProvider>();
        services.AddSingleton<IStorageService, StorageService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<ILauncherService, LauncherService>();
        services.AddSingleton<IAppLifetimeService>(new AppLifetimeService(lifetime));
        services.AddSingleton<IAppInstallation, StandaloneAppInstallation>();
        services.AddSingleton<IUpdateService, UpdateService>();

        // views
        services.AddTransient<MainWindow>();
        services.AddTransient<CursorInstallerMainContainer>();
        services.AddTransient<CursorsPage>();
        services.AddTransient<MetadataPage>();
        services.AddTransient<AppEntryPage>();
        services.AddTransient<SettingsPage>();

        // view models
        services.AddSingleton<CursorInstallerMainViewModel>();
        services.AddSingleton<CursorListViewModel>();
        services.AddSingleton<MetadataViewModel>();
        services.AddSingleton<AppEntryViewModel>();
        services.AddSingleton<SettingsViewModel>();
    }

    private sealed class SyncConsoleLoggerProvider : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new SyncConsoleLogger(categoryName);
        public void Dispose() { }
    }

    private sealed class SyncConsoleLogger(string categoryName) : ILogger
    {
        public bool IsEnabled(LogLevel logLevel) => true;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Console.WriteLine($"[{logLevel}] {categoryName}: {formatter(state, exception)}");
            if (exception is not null)
                Console.WriteLine(exception.ToString());
        }
    }
}
