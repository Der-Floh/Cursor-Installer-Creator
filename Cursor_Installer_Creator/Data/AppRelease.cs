namespace Cursor_Installer_Creator.Data;

public sealed record AppRelease(Version Version, IReadOnlyList<ReleaseAsset> Assets);
