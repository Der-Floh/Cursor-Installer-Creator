using System.Buffers.Binary;

namespace Cursor_Installer_Creator.Repository.SetupProgramRepo;

/// <summary>
/// Writes files in the SZDD format of compress.exe, which Windows Setup expands while it copies the files an INF lists.
/// </summary>
public static class SzddCompressor
{
    private const int HeaderLength = 14;
    private const byte CompressionMode = (byte)'A';
    private const int WindowSize = 4096;
    private const int WindowMask = WindowSize - 1;
    private const int WindowStart = WindowSize - 16;
    private const int MinMatchLength = 3;
    private const int MaxMatchLength = 18;
    private const int MaxDistance = WindowSize - MaxMatchLength;
    private const int MaxChainSteps = 256;
    private const int HashBits = 13;
    private const int ItemsPerGroup = 8;

    private static readonly byte[] Signature = [0x53, 0x5A, 0x44, 0x44, 0x88, 0xF0, 0x27, 0x33];

    /// <summary>
    /// Compresses <paramref name="data"/>. <paramref name="replacedFileNameCharacter"/> is the last character of the
    /// original file name, which the compressed file name replaces with an underscore.
    /// </summary>
    public static byte[] Compress(ReadOnlySpan<byte> data, char replacedFileNameCharacter)
    {
        using var output = new MemoryStream(HeaderLength + data.Length);
        WriteHeader(output, data.Length, replacedFileNameCharacter);
        WriteBody(output, data);
        return output.ToArray();
    }

    private static void WriteHeader(Stream output, int length, char replacedFileNameCharacter)
    {
        Span<byte> header = stackalloc byte[HeaderLength];
        Signature.CopyTo(header);
        header[Signature.Length] = CompressionMode;
        header[Signature.Length + 1] = (byte)replacedFileNameCharacter;
        BinaryPrimitives.WriteInt32LittleEndian(header[(Signature.Length + 2)..], length);
        output.Write(header);
    }

    private static void WriteBody(Stream output, ReadOnlySpan<byte> data)
    {
        var matchFinder = new MatchFinder(data.Length);
        Span<byte> group = stackalloc byte[1 + ItemsPerGroup * 2];
        var position = 0;
        while (position < data.Length)
        {
            var literalFlags = 0;
            var groupLength = 1;
            for (var item = 0; item < ItemsPerGroup && position < data.Length; item++)
            {
                matchFinder.InsertUpTo(data, position);
                var (length, source) = matchFinder.FindLongest(data, position);
                if (length >= MinMatchLength)
                {
                    var windowPosition = (WindowStart + source) & WindowMask;
                    group[groupLength++] = (byte)windowPosition;
                    group[groupLength++] = (byte)(((windowPosition >> 4) & 0xF0) | (length - MinMatchLength));
                    position += length;
                }
                else
                {
                    literalFlags |= 1 << item;
                    group[groupLength++] = data[position++];
                }
            }

            group[0] = (byte)literalFlags;
            output.Write(group[..groupLength]);
        }
    }

    private sealed class MatchFinder(int dataLength)
    {
        private readonly int[] _latestByHash = CreateEmptyHashTable();
        private readonly int[] _previousWithSameHash = new int[dataLength];
        private int _nextToInsert;

        public void InsertUpTo(ReadOnlySpan<byte> data, int position)
        {
            for (; _nextToInsert < position && _nextToInsert + MinMatchLength <= data.Length; _nextToInsert++)
            {
                var hash = Hash(data, _nextToInsert);
                _previousWithSameHash[_nextToInsert] = _latestByHash[hash];
                _latestByHash[hash] = _nextToInsert;
            }
        }

        public (int Length, int Source) FindLongest(ReadOnlySpan<byte> data, int position)
        {
            if (position + MinMatchLength > data.Length)
                return (0, 0);

            var maxLength = Math.Min(MaxMatchLength, data.Length - position);
            var best = (Length: 0, Source: 0);
            var candidate = _latestByHash[Hash(data, position)];
            for (var steps = 0; candidate >= 0 && position - candidate <= MaxDistance && steps < MaxChainSteps; steps++)
            {
                var length = MatchLength(data, candidate, position, maxLength);
                if (length > best.Length)
                {
                    best = (length, candidate);
                    if (length == maxLength)
                        break;
                }

                candidate = _previousWithSameHash[candidate];
            }

            return best;
        }

        private static int MatchLength(ReadOnlySpan<byte> data, int candidate, int position, int maxLength)
        {
            var length = 0;
            while (length < maxLength && data[candidate + length] == data[position + length])
                length++;
            return length;
        }

        private static int Hash(ReadOnlySpan<byte> data, int index)
            => (int)(((uint)(data[index] | data[index + 1] << 8 | data[index + 2] << 16) * 2654435761u) >> (32 - HashBits));

        private static int[] CreateEmptyHashTable()
        {
            var table = new int[1 << HashBits];
            Array.Fill(table, -1);
            return table;
        }
    }
}
