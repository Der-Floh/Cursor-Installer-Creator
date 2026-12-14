using Cursor_Installer_Creator.Data;

namespace Cursor_Installer_Creator.Service.PreviewServ;

public interface ISchemePreviewService
{
    Task<IReadOnlyList<SchemePreview>> CreatePreviewsAsync(InfFile infFile, int pointerSize, IReadOnlyCollection<PreviewTheme> themes, CancellationToken cancellationToken = default);
}
