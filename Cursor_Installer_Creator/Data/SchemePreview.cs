namespace Cursor_Installer_Creator.Data;

public sealed record SchemePreview(PreviewTheme Theme, byte[] Png)
{
    public override string ToString() => $"{Theme} preview ({Png.Length} bytes)";
}
