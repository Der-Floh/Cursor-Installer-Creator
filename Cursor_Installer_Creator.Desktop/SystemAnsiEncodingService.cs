using System.Text;

using Cursor_Installer_Creator.Service.EncodingServ;

namespace Cursor_Installer_Creator.Desktop;

internal sealed class SystemAnsiEncodingService : IAnsiEncodingService
{
    private const int SystemAnsiCodePage = 0;
    private const int Windows1252CodePage = 1252;

    private readonly Encoding _ansiEncoding;

    public SystemAnsiEncodingService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        _ansiEncoding = Encoding.GetEncoding(OperatingSystem.IsWindows() ? SystemAnsiCodePage : Windows1252CodePage);
    }

    public string Decode(ReadOnlySpan<byte> bytes)
        => _ansiEncoding.GetString(bytes);
}
