using System.IO.Compression;
using System.Text;

namespace Cursor_Installer_Creator.Setup;

internal sealed class PackagePayload
{
    private static readonly byte[] Marker = Encoding.ASCII.GetBytes("CISETUP1");
    private static readonly int TrailerLength = Marker.Length + sizeof(long);

    private readonly byte[] _archive;

    private PackagePayload(byte[] archive)
    {
        _archive = archive;
    }

    public static PackagePayload? TryRead(string programPath)
    {
        using var program = File.OpenRead(programPath);
        if (program.Length < TrailerLength)
            return null;

        var trailer = ReadAt(program, program.Length - TrailerLength, TrailerLength);
        if (!trailer.Take(Marker.Length).SequenceEqual(Marker))
            return null;

        var archiveLength = BitConverter.ToInt64(trailer, Marker.Length);
        if (archiveLength <= 0 || archiveLength > program.Length - TrailerLength)
            throw new InvalidDataException("The cursor scheme attached to this setup file is damaged.");

        return new PackagePayload(ReadAt(program, program.Length - TrailerLength - archiveLength, (int)archiveLength));
    }

    public void ExtractTo(string folder)
    {
        Directory.CreateDirectory(folder);
        using var archive = new ZipArchive(new MemoryStream(_archive, writable: false), ZipArchiveMode.Read);
        foreach (var entry in archive.Entries.Where(entry => entry.Name.Length > 0))
        {
            using var source = entry.Open();
            using var target = File.Create(Path.Combine(folder, entry.Name));
            source.CopyTo(target);
        }
    }

    private static byte[] ReadAt(Stream stream, long position, int length)
    {
        var buffer = new byte[length];
        stream.Seek(position, SeekOrigin.Begin);
        var offset = 0;
        while (offset < length)
        {
            var read = stream.Read(buffer, offset, length - offset);
            if (read == 0)
                throw new EndOfStreamException("The setup file ended before its attached cursor scheme.");
            offset += read;
        }

        return buffer;
    }
}
