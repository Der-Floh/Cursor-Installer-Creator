namespace Cursor_Installer_Creator.ViewModels;

public sealed class ImportSchemeTile
{
    public static ImportSchemeTile Instance { get; } = new();

    private ImportSchemeTile() { }

    public override string ToString() => nameof(ImportSchemeTile);
}
