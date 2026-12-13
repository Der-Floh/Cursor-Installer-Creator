using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Service.SystemCursorServ;

public sealed class SystemCursorService(ILogger<SystemCursorService> logger) : ISystemCursorService
{
    private const uint SpiSetCursors = 0x0057;
    private const uint SpifUpdateIniFile = 0x01;
    private const uint SpifSendChange = 0x02;

    private readonly ILogger<SystemCursorService> _logger = logger;

    [SupportedOSPlatform("windows")]
    public void ReloadCursors()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Only Windows can reload its pointers.");

        if (SystemParametersInfo(SpiSetCursors, 0, IntPtr.Zero, SpifUpdateIniFile | SpifSendChange) == 0)
            _logger.LogWarning("Windows didn't reload the pointers (error {Error}); the new scheme shows after the next sign-in", Marshal.GetLastPInvokeError());
        else
            _logger.LogDebug("Windows reloaded the pointers");
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    private static extern int SystemParametersInfo(uint action, uint parameter, IntPtr value, uint flags);
}
