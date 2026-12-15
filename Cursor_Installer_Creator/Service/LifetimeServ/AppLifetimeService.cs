using Avalonia.Controls.ApplicationLifetimes;

namespace Cursor_Installer_Creator.Service.LifetimeServ;

public sealed class AppLifetimeService : IAppLifetimeService
{
    private readonly IControlledApplicationLifetime? _lifetime;

    public AppLifetimeService(IApplicationLifetime? lifetime)
    {
        _lifetime = lifetime as IControlledApplicationLifetime;
        _lifetime?.Exit += (_, _) => Exiting?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Exiting;

    public void Shutdown() => _lifetime?.Shutdown();
}
