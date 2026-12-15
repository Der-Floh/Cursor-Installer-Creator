namespace Cursor_Installer_Creator.Data;

public sealed record ReleaseAsset(string Name, Uri DownloadUri, long Size, string? Sha256);
