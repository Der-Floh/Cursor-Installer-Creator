using Avalonia.Platform;

using Cursor_Installer_Creator.Data;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Repository.SetupProgramRepo;

public sealed class SetupProgramRepository : ISetupProgramRepository
{
    private static readonly Uri SetupProgramUri = new($"avares://{nameof(Cursor_Installer_Creator)}/Resources/{Constants.SetupProgramFileName}");

    private readonly Lazy<byte[]> _setupProgram;
    private readonly Lazy<byte[]> _compressedUninstaller;
    private readonly ILogger<SetupProgramRepository> _logger;

    public SetupProgramRepository(ILogger<SetupProgramRepository> logger)
    {
        _logger = logger;
        _setupProgram = new Lazy<byte[]>(LoadSetupProgram);
        _compressedUninstaller = new Lazy<byte[]>(CompressUninstaller);
    }

    public ReadOnlyMemory<byte> GetSetupProgram()
        => _setupProgram.Value;

    public ReadOnlyMemory<byte> GetCompressedUninstaller()
        => _compressedUninstaller.Value;

    private static byte[] LoadSetupProgram()
    {
        using var stream = AssetLoader.Open(SetupProgramUri);
        using var setupProgram = new MemoryStream();
        stream.CopyTo(setupProgram);
        return setupProgram.ToArray();
    }

    private byte[] CompressUninstaller()
    {
        var setupProgram = _setupProgram.Value;
        var compressed = SzddCompressor.Compress(setupProgram, Constants.UninstallerFileName[^1]);
        _logger.LogDebug("Compressed the uninstaller from {Size} to {CompressedSize} bytes", setupProgram.Length, compressed.Length);
        return compressed;
    }
}
