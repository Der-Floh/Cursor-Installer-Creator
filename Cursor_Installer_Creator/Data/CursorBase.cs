using CommunityToolkit.Mvvm.ComponentModel;

namespace Cursor_Installer_Creator.Data;

public abstract partial class CursorBase : ObservableObject, ICursor
{
    [ObservableProperty]
    public partial byte[] CursorBytes { get; set; }

    [ObservableProperty]
    public partial CursorAssignment? Assignment { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnimated))]
    public partial CursorType Type { get; set; }

    public string FileExtension => Type.ToString().ToLowerInvariant();

    public string? FileName { get; }

    public bool IsAnimated => Type == CursorType.ani;

    protected CursorBase(byte[] cursorBytes, CursorType type, CursorAssignment? assignment = null, string? fileName = null)
    {
        CursorBytes = cursorBytes;
        Type = type;
        Assignment = assignment;
        FileName = fileName;
    }

    public abstract Task<CursorAnimationFrame[]> GetCursorFramesAsync(int targetSize = 0, CancellationToken cancellationToken = default);

    public abstract Task<CursorAnimationFrame[]> GetScreenFramesAsync(int screenPixels, CancellationToken cancellationToken = default);

    public abstract Task<int> GetLargestImageSizeAsync(CancellationToken cancellationToken = default);

    public override string ToString()
        => $"{Assignment?.ToString() ?? "Unknown"} ({Type})";
}
