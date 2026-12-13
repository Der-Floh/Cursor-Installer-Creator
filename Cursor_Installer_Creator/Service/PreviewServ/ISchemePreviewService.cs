using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.PreviewServ;

public interface ISchemePreviewService
{
    Task<byte[]?> CreatePreviewAsync(InfFile infFile, CancellationToken cancellationToken = default);
}
