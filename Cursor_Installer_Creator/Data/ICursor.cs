namespace Cursor_Installer_Creator.Data;

public interface ICursor
{
    byte[] CursorBytes { get; }
    CursorType Type { get; }
    string FileExtension { get; }
    string? FileName { get; }
    bool IsAnimated { get; }
    CursorAssignment? Assignment { get; set; }

    Task<CursorAnimationFrame[]> GetCursorFramesAsync(int targetSize = 0, CancellationToken cancellationToken = default);
    Task<CursorAnimationFrame[]> GetScreenFramesAsync(int screenPixels, CancellationToken cancellationToken = default);
    Task<int> GetLargestImageSizeAsync(CancellationToken cancellationToken = default);
}
