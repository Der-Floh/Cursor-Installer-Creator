using Avalonia.Platform;

using Cursor_Installer_Creator.Data;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Repository.UninstallerRepo;

public sealed class UninstallerRepository : IUninstallerRepository
{
    private static readonly Uri UninstallerUri = new($"avares://{nameof(Cursor_Installer_Creator)}/Resources/{Constants.UninstallerFileName}");

    private readonly Lazy<byte[]> _compressedUninstaller;
    private readonly ILogger<UninstallerRepository> _logger;

    public UninstallerRepository(ILogger<UninstallerRepository> logger)
    {
        _logger = logger;
        _compressedUninstaller = new Lazy<byte[]>(LoadCompressedUninstaller);
    }

    public ReadOnlyMemory<byte> GetCompressedUninstaller()
        => _compressedUninstaller.Value;

    private byte[] LoadCompressedUninstaller()
    {
        using var stream = AssetLoader.Open(UninstallerUri);
        using var uninstaller = new MemoryStream();
        stream.CopyTo(uninstaller);

        var compressed = SzddCompressor.Compress(uninstaller.GetBuffer().AsSpan(0, (int)uninstaller.Length), Constants.UninstallerFileName[^1]);
        _logger.LogDebug("Compressed the uninstaller from {Size} to {CompressedSize} bytes", uninstaller.Length, compressed.Length);
        return compressed;
    }
}
