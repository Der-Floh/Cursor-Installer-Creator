using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.InfServ;

public interface IInfParserService
{
    InfFile Parse(string content);

    /// <summary>
    /// Parses an .inf. A byte order mark sets the encoding. Without one, valid UTF-8 is read as UTF-8 and anything else
    /// in the ANSI code page, which is how Windows Setup reads such files.
    /// </summary>
    Task<InfFile> ParseAsync(Stream stream, CancellationToken cancellationToken = default);
    Task<InfFile> ParseAsync(string content, CancellationToken cancellationToken = default);
    string Serialize(InfFile infFile);
}
