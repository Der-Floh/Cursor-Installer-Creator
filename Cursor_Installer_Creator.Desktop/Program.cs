using Avalonia;

using Cursor_Installer_Creator.Service.EncodingServ;
using Cursor_Installer_Creator.Service.UpdateServ;

using Microsoft.Extensions.DependencyInjection;

using Velopack;
using Velopack.Locators;

namespace Cursor_Installer_Creator.Desktop;

internal sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build().Run();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(() => new App(ConfigurePlatformServices))
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

    private static void ConfigurePlatformServices(IServiceCollection services)
    {
        services.AddSingleton<IAnsiEncodingService, SystemAnsiEncodingService>();

        if (OperatingSystem.IsWindows() && VelopackLocator.IsCurrentSet && VelopackLocator.Current.CurrentlyInstalledVersion is not null)
        {
            services.AddSingleton(VelopackLocator.Current);
            services.AddSingleton<IAppInstallation, VelopackAppInstallation>();
        }
    }
}
