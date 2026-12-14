using Avalonia;
using Avalonia.Styling;

using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.ThemeServ;

public sealed class ThemeService : IThemeService
{
    public void Apply(AppTheme theme)
    {
        if (Application.Current is not { } application)
            return;

        application.RequestedThemeVariant = theme switch
        {
            AppTheme.System => ThemeVariant.Default,
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => throw new NotSupportedException($"Unsupported app theme: {theme}"),
        };
    }
}
