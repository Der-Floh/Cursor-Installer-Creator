namespace Cursor_Installer_Creator.Service.EncodingServ;

/// <summary>
/// Decodes Windows-1252, the ANSI code page of English and Western European Windows, without loading the code page
/// tables of System.Text.Encoding.CodePages. Platforms that know the system's ANSI code page register their own service.
/// </summary>
public sealed class Windows1252EncodingService : IAnsiEncodingService
{
    private const int FirstRemappedByte = 0x80;
    private const int LastRemappedByte = 0x9F;

    private static readonly char[] RemappedCharacters =
    [
        '€', '\u0081', '‚', 'ƒ', '„', '…', '†', '‡',
        'ˆ', '‰', 'Š', '‹', 'Œ', '\u008D', 'Ž', '\u008F',
        '\u0090', '‘', '’', '“', '”', '•', '–', '—',
        '˜', '™', 'š', '›', 'œ', '\u009D', 'ž', 'Ÿ',
    ];

    public string Decode(ReadOnlySpan<byte> bytes)
    {
        var characters = new char[bytes.Length];
        for (var i = 0; i < bytes.Length; i++)
            characters[i] = ToCharacter(bytes[i]);
        return new string(characters);
    }

    private static char ToCharacter(byte value)
        => value is >= FirstRemappedByte and <= LastRemappedByte ? RemappedCharacters[value - FirstRemappedByte] : (char)value;
}
