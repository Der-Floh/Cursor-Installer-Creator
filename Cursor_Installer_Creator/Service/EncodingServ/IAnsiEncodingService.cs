namespace Cursor_Installer_Creator.Service.EncodingServ;

public interface IAnsiEncodingService
{
    /// <summary>
    /// Decodes text in the ANSI code page, which Windows Setup assumes for an .inf without a byte order mark.
    /// </summary>
    string Decode(ReadOnlySpan<byte> bytes);
}
