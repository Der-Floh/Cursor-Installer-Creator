using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Text;

using Avalonia.Platform;
using Avalonia.Platform.Storage;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Extensions;
using Cursor_Installer_Creator.Repository.CursorAssignmentRepo;
using Cursor_Installer_Creator.Repository.CursorRepo;
using Cursor_Installer_Creator.Repository.SetupProgramRepo;
using Cursor_Installer_Creator.Service.InfServ;
using Cursor_Installer_Creator.Service.PreviewServ;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Repository.InfFileRepo;

public sealed class InfFileRepository : IInfFileRepository
{
    private static readonly UTF8Encoding _utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly UTF8Encoding _utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);
    // Windows Setup reads an .inf without a byte order mark as ANSI and refuses one that starts with a UTF-8 byte order mark.
    private static readonly UnicodeEncoding _infEncoding = new(bigEndian: false, byteOrderMark: true);
    private static readonly char[] _invalidFileNameCharacters = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    private readonly IInfParserService _infParserService;
    private readonly ICursorAssignmentRepository _cursorAssignmentRepository;
    private readonly ICursorRepository _cursorRepository;
    private readonly ISetupProgramRepository _setupProgramRepository;
    private readonly ISchemePreviewService _schemePreviewService;
    private readonly ILogger<InfFileRepository> _logger;

    public InfFileRepository(IInfParserService infParserService, ICursorAssignmentRepository cursorAssignmentRepository, ICursorRepository cursorRepository, ISetupProgramRepository setupProgramRepository, ISchemePreviewService schemePreviewService, ILogger<InfFileRepository> logger)
    {
        _infParserService = infParserService;
        _cursorAssignmentRepository = cursorAssignmentRepository;
        _cursorRepository = cursorRepository;
        _setupProgramRepository = setupProgramRepository;
        _schemePreviewService = schemePreviewService;
        _logger = logger;
    }

    public async Task<InfFile?> GetInfFileFromFileAsync(IStorageFile file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        _logger.LogDebug("Loading INF file: {FileName}", file.Name);
        await using var stream = await file.OpenReadAsync();
        var infFile = await _infParserService.ParseAsync(stream, cancellationToken: cancellationToken);
        await AddMissingCursorEntriesAsync(infFile);
        _logger.LogDebug("Loaded INF file: {FileName}, SchemeName={SchemeName}, cursors={Count}", file.Name, infFile.SchemeName, infFile.Cursors.Count);
        return infFile;
    }

    public async Task<InfFile?> GetInfFileFromBytesAsync(byte[] data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        _logger.LogDebug("Loading INF from byte array, length={Length}", data.Length);
        await using var stream = new MemoryStream(data, writable: false);
        var infFile = await _infParserService.ParseAsync(stream, cancellationToken: cancellationToken);
        await AddMissingCursorEntriesAsync(infFile);
        _logger.LogDebug("Loaded INF from bytes: SchemeName={SchemeName}, cursors={Count}", infFile.SchemeName, infFile.Cursors.Count);
        return infFile;
    }

    public async Task<InfFile?> GetInfFileFromTextAsync(string data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(data);

        var infFile = await _infParserService.ParseAsync(data, cancellationToken: cancellationToken);
        await AddMissingCursorEntriesAsync(infFile);
        return infFile;
    }

    public async Task<InfFile?> FindInstalledInfFileAsync(string folder, string schemeName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentException.ThrowIfNullOrWhiteSpace(schemeName);

        foreach (var path in ListInfFiles(folder))
        {
            try
            {
                await using var stream = File.OpenRead(path);
                var infFile = await _infParserService.ParseAsync(stream, cancellationToken);
                if (string.Equals(infFile.SchemeName?.Trim(), schemeName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("Loaded the details of {SchemeName} from {Path}", schemeName, path);
                    return infFile;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _logger.LogWarning(ex, "Skipping {Path} while looking for the details of {SchemeName}", path, schemeName);
            }
        }

        return null;
    }

    private IEnumerable<string> ListInfFiles(string folder)
    {
        try
        {
            return [.. Directory.EnumerateFiles(folder, "*" + Constants.InfFileExtension)
                .OrderBy(path => !string.Equals(Path.GetFileName(path), Constants.DefaultInstallerFileName, StringComparison.OrdinalIgnoreCase))
                .ThenBy(path => path, StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Couldn't look for .inf files in {Folder}", folder);
            return [];
        }
    }

    public async Task AddMissingCursorEntriesAsync(InfFile infFile)
    {
        var assignments = _cursorAssignmentRepository.GetAllAssignments().ToList();
        assignments.RemoveAll(x => infFile.Cursors.Any(c => c.Assignment == x));
        foreach (var assignment in assignments)
        {
            infFile.Cursors.Add(new InfCursorEntry
            {
                Assignment = assignment,
            });
        }
        _logger.LogDebug("Added {Count} missing cursor entries", assignments.Count);
    }

    public async Task WriteInfPackageAsync(InfFile infFile, IStorageFolder destination, PreviewOptions preview, bool archive = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(infFile);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(preview);

        if (string.IsNullOrWhiteSpace(infFile.SchemeName) || string.IsNullOrWhiteSpace(infFile.Provider))
            throw new InvalidOperationException("Package Name and Provider are required for export.");

        _logger.LogInformation("Exporting INF package: SchemeName={SchemeName}, archive={Archive}", infFile.SchemeName, archive);

        if (archive)
        {
            await WriteInfPackageArchiveAsync(infFile, destination, preview, cancellationToken);
            return;
        }

        var cleanedInfFile = await CreateCleanedInfFileAsync(infFile);
        var packageFolderName = ToFileName(cleanedInfFile.SchemeName);
        var packageFolder = await destination.CreateFolderAsync(packageFolderName)
            ?? throw new InvalidOperationException($"Could not create the folder '{packageFolderName}'.");
        await WriteFilesAsync(packageFolder, await GetSharedPackageFilesAsync(cleanedInfFile, preview, cancellationToken), cancellationToken);
    }

    public async Task WriteInstallFilesAsync(InfFile infFile, IStorageFolder destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(infFile);
        ArgumentNullException.ThrowIfNull(destination);

        var cleanedInfFile = await CreateCleanedInfFileAsync(infFile);
        await WriteFilesAsync(destination, GetInstallFiles(cleanedInfFile), cancellationToken);
    }

    private static async Task WriteFilesAsync(IStorageFolder destination, IEnumerable<PackageFile> files, CancellationToken cancellationToken)
    {
        foreach (var file in files)
        {
            var storageFile = await destination.CreateFileAsync(file.Name)
                ?? throw new InvalidOperationException($"Could not create package file '{file.Name}'.");
            await using var stream = await storageFile.OpenWriteAsync();
            await stream.WriteAsync(file.Content, cancellationToken);
        }
    }

    public async Task WriteInfPackageArchiveAsync(InfFile infFile, IStorageFolder destination, PreviewOptions preview, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(infFile);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(preview);

        var cleanedInfFile = await CreateCleanedInfFileAsync(infFile);

        var zipStorageFile = await destination.CreateFileAsync($"{ToFileName(cleanedInfFile.SchemeName)}.zip")
            ?? throw new InvalidOperationException("Could not create archive file.");

        // ZipArchive writes synchronously, which the browser's file stream rejects, so the archive is built in memory first.
        await using var archive = new MemoryStream();
        await WriteArchiveAsync(archive, await GetSharedPackageFilesAsync(cleanedInfFile, preview, cancellationToken), cancellationToken);
        archive.Position = 0;

        await using var output = await zipStorageFile.OpenWriteAsync();
        await archive.CopyToAsync(output, cancellationToken);
    }

    private static async Task WriteArchiveAsync(Stream destination, IEnumerable<PackageFile> files, CancellationToken cancellationToken)
    {
        using var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entry = archive.CreateEntry(file.Name, CompressionLevel.Optimal);

            await using var entryStream = entry.Open();
            await entryStream.WriteAsync(file.Content, cancellationToken);
        }
    }

    public async Task WriteInfPackageInstallerAsync(InfFile infFile, IStorageFolder destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(infFile);
        ArgumentNullException.ThrowIfNull(destination);

        if (string.IsNullOrWhiteSpace(infFile.SchemeName) || string.IsNullOrWhiteSpace(infFile.Provider))
            throw new InvalidOperationException("Package Name and Provider are required for export.");

        _logger.LogInformation("Exporting installer script: SchemeName={SchemeName}", infFile.SchemeName);

        var cleanedInfFile = await CreateCleanedInfFileAsync(infFile);

        var scriptContent = await BuildInstallerScriptAsync(cleanedInfFile, GetInstallFiles(cleanedInfFile), cancellationToken);

        var installerFile = await destination.CreateFileAsync(GetSetupFileName(cleanedInfFile, ".bat"))
            ?? throw new InvalidOperationException("Could not create installer file.");

        await using var stream = await installerFile.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, _utf8NoBom);
        await writer.WriteAsync(scriptContent);
    }

    public async Task WriteInfPackageSetupAsync(InfFile infFile, IStorageFolder destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(infFile);
        ArgumentNullException.ThrowIfNull(destination);

        if (string.IsNullOrWhiteSpace(infFile.SchemeName) || string.IsNullOrWhiteSpace(infFile.Provider))
            throw new InvalidOperationException("Package Name and Provider are required for export.");

        _logger.LogInformation("Exporting setup program: SchemeName={SchemeName}", infFile.SchemeName);

        var cleanedInfFile = await CreateCleanedInfFileAsync(infFile);

        await using var payload = new MemoryStream();
        await WriteArchiveAsync(payload, GetSetupFiles(cleanedInfFile), cancellationToken);

        var setupFile = await destination.CreateFileAsync(GetSetupFileName(cleanedInfFile, ".exe"))
            ?? throw new InvalidOperationException("Could not create setup file.");

        await using var stream = await setupFile.OpenWriteAsync();
        await stream.WriteAsync(_setupProgramRepository.GetSetupProgram(), cancellationToken);
        await stream.WriteAsync(payload.GetBuffer().AsMemory(0, (int)payload.Length), cancellationToken);
        await stream.WriteAsync(CreateSetupTrailer(payload.Length), cancellationToken);
    }

    private static string GetSetupFileName(InfFile infFile, string extension)
        => $"{ToFileName(infFile.SchemeName).Replace(' ', '_')}{Constants.SetupFileSuffix}{extension}";

    private static string ToFileName(string? schemeName)
    {
        var name = string.Concat((schemeName ?? string.Empty).Select(character => char.IsControl(character) || _invalidFileNameCharacters.Contains(character) ? '_' : character))
            .Trim()
            .TrimEnd('.');
        return name.Length == 0 ? Constants.DefaultInstallerSchemeName : name;
    }

    private static byte[] CreateSetupTrailer(long payloadLength)
    {
        var marker = Encoding.ASCII.GetBytes(Constants.SetupPayloadMarker);
        var trailer = new byte[marker.Length + sizeof(long)];
        marker.CopyTo(trailer, 0);
        BinaryPrimitives.WriteInt64LittleEndian(trailer.AsSpan(marker.Length), payloadLength);
        return trailer;
    }

    private static async Task<string> BuildInstallerScriptAsync(InfFile infFile, IEnumerable<PackageFile> files, CancellationToken cancellationToken)
    {
        using var stream = AssetLoader.Open(new Uri($"avares://{nameof(Cursor_Installer_Creator)}/Resources/inf-installer.ps1"));
        using var reader = new StreamReader(stream, _utf8NoBom);
        var template = await reader.ReadToEndAsync(cancellationToken);

        var schemeName = infFile.SchemeName!;
        var provider = infFile.Provider!;
        var layout = InstallLayout.For(infFile);
        var filesDict = string.Join(Environment.NewLine + "    ", files.Select(file => $"'{file.Name}' = '{EncodeGzipBase64(file.Content)}'"));

        return template
            .Replace("{{SCHEME_NAME_BASE64}}", EncodeUtf8Base64(schemeName))
            .Replace("{{PROVIDER_BASE64}}", EncodeUtf8Base64(provider))
            .Replace("{{SCHEME_NAME}}", schemeName)
            .Replace("{{PROVIDER}}", provider)
            .Replace("{{REQUIRES_ADMIN}}", layout.RequiresAdmin ? "true" : "false")
            .Replace("{{SCHEMES_KEY}}", layout.PowerShellSchemesKey)
            // Some auto-formatters expand {{token}} to { { token } } inside PS1 files; the second Replace handles that.
            .Replace("{{FILES_DICT}}", filesDict).Replace("{ { FILES_DICT } }", filesDict);
    }

    private IEnumerable<PackageFile> GetInstallFiles(InfFile infFile)
    {
        foreach (var cursorEntry in infFile.Cursors)
        {
            var cursor = cursorEntry.Cursor!;
            yield return new PackageFile($"{cursor.Assignment!.WindowsInstall}.{cursor.FileExtension}", cursor.CursorBytes);
        }

        if (infFile.AppEntry.IsEnabled)
            yield return new PackageFile(Constants.CompressedUninstallerFileName, _setupProgramRepository.GetCompressedUninstaller());

        yield return new PackageFile(Constants.DefaultInstallerFileName, SerializeInf(infFile));
    }

    private IEnumerable<PackageFile> GetSetupFiles(InfFile infFile)
    {
        foreach (var file in GetInstallFiles(infFile))
            yield return file;

        if (!infFile.AskForInstallScope)
            yield break;

        var otherScope = infFile.Scope == InstallScope.AllUsers ? InstallScope.CurrentUser : InstallScope.AllUsers;
        var variantFileName = otherScope == InstallScope.AllUsers ? Constants.AllUsersInfFileName : Constants.CurrentUserInfFileName;
        yield return new PackageFile(variantFileName, SerializeInf(infFile.WithScope(otherScope)));
    }

    private async Task<IReadOnlyList<PackageFile>> GetSharedPackageFilesAsync(InfFile infFile, PreviewOptions preview, CancellationToken cancellationToken)
    {
        List<PackageFile> files = [.. GetInstallFiles(infFile)];
        if (infFile.HasCredits)
            files.Add(new PackageFile(Constants.CreditsFileName, CreateCreditsFile(infFile)));

        if (preview.IsEnabled)
            files.AddRange(await CreatePreviewFilesAsync(infFile, preview, cancellationToken));

        return files;
    }

    private async Task<IEnumerable<PackageFile>> CreatePreviewFilesAsync(InfFile infFile, PreviewOptions preview, CancellationToken cancellationToken)
    {
        PreviewTheme[] themes = preview.Theme switch
        {
            PreviewThemeChoice.Light => [PreviewTheme.Light],
            PreviewThemeChoice.Dark => [PreviewTheme.Dark],
            PreviewThemeChoice.Both => [PreviewTheme.Light, PreviewTheme.Dark],
            _ => throw new NotSupportedException($"Unsupported preview theme: {preview.Theme}"),
        };

        var previews = await _schemePreviewService.CreatePreviewsAsync(infFile, preview.PointerSize, themes, cancellationToken);
        return previews.Select(image => new PackageFile(GetPreviewFileName(preview.Theme, image.Theme), image.Png));
    }

    private static string GetPreviewFileName(PreviewThemeChoice choice, PreviewTheme theme)
        => choice == PreviewThemeChoice.Both
            ? string.Format(CultureInfo.InvariantCulture, Constants.ThemedPreviewFileNameFormat, theme.ToString().ToLowerInvariant())
            : Constants.PreviewFileName;

    private static byte[] CreateCreditsFile(InfFile infFile)
    {
        List<string> lines = [infFile.SchemeName!, $"Pointers by {infFile.Provider}"];
        if (!string.IsNullOrWhiteSpace(infFile.Artist))
            lines.Add($"Artwork by {infFile.Artist.Trim()}");

        if (!string.IsNullOrWhiteSpace(infFile.License))
            lines.AddRange(["", "License", infFile.License.Trim()]);

        var text = string.Join("\r\n", lines).ReplaceLineEndings("\r\n") + "\r\n";
        return [.. _utf8WithBom.GetPreamble(), .. _utf8WithBom.GetBytes(text)];
    }

    private byte[] SerializeInf(InfFile infFile)
        => [.. _infEncoding.GetPreamble(), .. _infEncoding.GetBytes(_infParserService.Serialize(infFile))];

    private static string EncodeUtf8Base64(string value) => Convert.ToBase64String(_utf8NoBom.GetBytes(value));

    private static string EncodeGzipBase64(ReadOnlyMemory<byte> data)
    {
        using var output = new MemoryStream();
        using (var gz = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gz.Write(data.Span);
        }
        return Convert.ToBase64String(output.ToArray());
    }

    private sealed record PackageFile(string Name, ReadOnlyMemory<byte> Content);

    private async Task<InfFile> CreateCleanedInfFileAsync(InfFile infFile)
    {
        var cleaned = infFile.CloneMetadata();

        var candidates = infFile.Cursors.Where(x => x is not null && x.Cursor is not null).ToList();

        if (candidates.Any(x => x.Assignment is null))
            throw new InvalidOperationException("All cursor entries must have an assigned cursor and assignment.");

        var defaultBytesById = await GetDefaultBytesByAssignmentIdAsync(candidates);
        cleaned.Cursors.AddRange(candidates.Where(x => !IsDefaultCursor(x, defaultBytesById)));

        if (cleaned.Cursors.Count == 0)
            throw new InvalidOperationException("Package contains no non-default cursors - customize at least one cursor before creating a package.");

        return cleaned;
    }

    private async Task<Dictionary<int, byte[]>> GetDefaultBytesByAssignmentIdAsync(IEnumerable<InfCursorEntry> entries)
    {
        var defaultBytesById = new Dictionary<int, byte[]>();
        foreach (var assignment in entries.Select(x => x.Assignment!).DistinctBy(a => a.Id))
        {
            var defaultCursor = await _cursorRepository.GetDefaultCursorAsync(assignment);
            if (defaultCursor is not null)
                defaultBytesById[assignment.Id] = defaultCursor.CursorBytes;
        }
        return defaultBytesById;
    }

    private static bool IsDefaultCursor(InfCursorEntry entry, IReadOnlyDictionary<int, byte[]> defaultBytesById)
        => defaultBytesById.TryGetValue(entry.Assignment!.Id, out var defaultBytes)
            && entry.Cursor!.CursorBytes.SequenceEqual(defaultBytes);
}
