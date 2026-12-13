using Avalonia;
using Avalonia.Browser;
using Avalonia.Media;

using Cursor_Installer_Creator;
using Cursor_Installer_Creator.Browser;
using Cursor_Installer_Creator.Repository.SettingsRepo;

using Microsoft.Extensions.DependencyInjection;

internal sealed partial class Program
{
    private const string InterFontFamily = "fonts:Inter#Inter";

    private static Task Main(string[] args) => BuildAvaloniaApp()
            .WithInterFont()
            .With(new FontManagerOptions { DefaultFamilyName = InterFontFamily })
#if DEBUG
            .WithDeveloperTools()
#endif
            .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(() => new App(services => services.AddSingleton<ISettingsRepository, BrowserSettingsRepository>()));
}
