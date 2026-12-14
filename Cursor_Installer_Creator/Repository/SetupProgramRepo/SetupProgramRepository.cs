using Avalonia.Platform;

using Cursor_Installer_Creator.Data;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Repository.SetupProgramRepo;

public sealed class SetupProgramRepository : ISetupProgramRepository
{
    private static readonly Uri SetupProgramUri = new($"avares://{nameof(Cursor_Installer_Creator)}/Resources/{Constants.SetupProgramFileName}");
    private static readonly Uri UninstallerUri = new($"avares://{nameof(Cursor_Installer_Creator)}/Resources/{Constants.UninstallerFileName}");

    private readonly Lazy<byte[]> _setupProgram;
    private readonly Lazy<byte[]> _compressedUninstaller;
    private readonly ILogger<SetupProgramRepository> _logger;

    public SetupProgramRepository(ILogger<SetupProgramRepository> logger)
    {
        _logger = logger;
        _setupProgram = new Lazy<byte[]>(() => LoadProgram(SetupProgramUri));
        _compressedUninstaller = new Lazy<byte[]>(CompressUninstaller);
    }

    public ReadOnlyMemory<byte> GetSetupProgram()
        => _setupProgram.Value;

    public ReadOnlyMemory<byte> GetCompressedUninstaller()
        => _compressedUninstaller.Value;

    private static byte[] LoadProgram(Uri uri)
    {
        using var stream = AssetLoader.Open(uri);
        using var program = new MemoryStream();
        stream.CopyTo(program);
        return program.ToArray();
    }

    private byte[] CompressUninstaller()
    {
        var uninstaller = LoadProgram(UninstallerUri);
        var compressed = SzddCompressor.Compress(uninstaller);
        _logger.LogDebug("Compressed the uninstaller from {Size} to {CompressedSize} bytes", uninstaller.Length, compressed.Length);
        return compressed;
    }
}
