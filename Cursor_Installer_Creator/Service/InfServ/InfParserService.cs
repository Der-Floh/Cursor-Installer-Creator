using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Unicode;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Repository.CursorAssignmentRepo;
using Cursor_Installer_Creator.Service.EncodingServ;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Service.InfServ;

public sealed class InfParserService : IInfParserService
{
    private const string CopyIgnoringVersionFlag = "0x00000004";
    private const string CustomGeneratorSection = "CustomGenerator";
    private const string CustomMetadataSection = "CustomMetadata";
    private const string CustomAppDataSection = "CustomAppData";
    private const string InstallScopeKey = "InstallScope";
    private const string AskForInstallScopeKey = "AskForInstallScope";
    private const string SwitchToSchemeKey = "SwitchToScheme";
    private const string DescriptionKey = "Description";
    private const string ArtistKey = "Artist";
    private const string LicenseKey = "License";
    private const string InfoUrlKey = "InfoUrl";
    private const string HelpUrlKey = "HelpUrl";
    private const string UpdateInfoUrlKey = "UpdateInfoUrl";
    private const string ReadmeUrlKey = "ReadmeUrl";
    private const string NoModifyKey = "NoModify";
    private const string NoRepairKey = "NoRepair";
    private const string IconKey = "Icon";
    private const string ActivePointersKey = @"Control Panel\Cursors";

    private readonly ICursorAssignmentRepository _cursorAssignmentRepository;
    private readonly IAnsiEncodingService _ansiEncodingService;
    private readonly ILogger<InfParserService> _logger;

    public InfParserService(ICursorAssignmentRepository cursorAssignmentRepository, IAnsiEncodingService ansiEncodingService, ILogger<InfParserService> logger)
    {
        _cursorAssignmentRepository = cursorAssignmentRepository;
        _ansiEncodingService = ansiEncodingService;
        _logger = logger;
    }

    public InfFile Parse(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("INF content cannot be null or empty.", nameof(content));

        _logger.LogDebug("Parsing INF content, length={Length} characters", content.Length);
        var parsed = ParseInf(content);
        _logger.LogDebug("Parsed {SectionCount} INF sections: {Sections}", parsed.Sections.Count, string.Join(", ", parsed.Sections.Keys));
        return BuildInfFile(parsed);
    }

    public async Task<InfFile> ParseAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!stream.CanRead)
            throw new ArgumentException("The provided stream must be readable.", nameof(stream));

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        var content = Decode(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        _logger.LogDebug("Read {Length} characters from INF stream", content.Length);
        var infFile = Parse(content);
        var sorted = infFile.Cursors.OrderBy(c => c.Assignment?.Order).ToList();
        infFile.Cursors.Clear();
        foreach (var entry in sorted)
            infFile.Cursors.Add(entry);
        return infFile;
    }

    private string Decode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(Encoding.Unicode.Preamble))
            return Encoding.Unicode.GetString(bytes[Encoding.Unicode.Preamble.Length..]);
        if (bytes.StartsWith(Encoding.BigEndianUnicode.Preamble))
            return Encoding.BigEndianUnicode.GetString(bytes[Encoding.BigEndianUnicode.Preamble.Length..]);
        if (bytes.StartsWith(Encoding.UTF8.Preamble))
            return Encoding.UTF8.GetString(bytes[Encoding.UTF8.Preamble.Length..]);

        return Utf8.IsValid(bytes) ? Encoding.UTF8.GetString(bytes) : _ansiEncodingService.Decode(bytes);
    }

    public Task<InfFile> ParseAsync(string content, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Parse(content));
    }

    private InfFile BuildInfFile(ParsedInf parsed)
    {
        var assignments = _cursorAssignmentRepository
            .GetAllAssignments()
            .OrderBy(x => x.Order)
            .ToArray();

        var inf = new InfFile();

        ReadVersion(parsed, inf);
        _logger.LogDebug("INF version: Provider={Provider}, Signature={Signature}, DriverVer={DriverVer}", inf.Provider, inf.Signature, inf.DriverVer);

        ReadAppEntry(parsed, inf);

        var diskSubdirs = ParseSourceDisksNames(parsed);
        var fileDisks = ParseSourceDisksFiles(parsed);

        if (TryReadSchemeEntry(parsed, assignments, inf, diskSubdirs, fileDisks))
        {
            _logger.LogInformation("INF loaded via Scheme.Reg entry: SchemeName={SchemeName}, cursors={Count}", inf.SchemeName, inf.Cursors.Count);
        }
        else
        {
            _logger.LogDebug("No Scheme.Reg entry found, falling back to per-cursor registry entries");
            TryReadCursorEntries(parsed, inf, diskSubdirs, fileDisks);
            _logger.LogInformation("INF loaded via per-cursor entries: SchemeName={SchemeName}, cursors={Count}", inf.SchemeName, inf.Cursors.Count);
        }

        ReadCustomMetadata(parsed, inf);
        LogSkippedEntries(inf);
        return inf;
    }

    private static void ReadCustomMetadata(ParsedInf parsed, InfFile inf)
    {
        inf.SwitchToScheme = SwitchesActivePointers(parsed);
        if (!parsed.Sections.TryGetValue(CustomMetadataSection, out var section))
            return;

        inf.Description = ReadCustomText(section, DescriptionKey);
        inf.License = ReadCustomText(section, LicenseKey);
        foreach (var (key, value) in section.Directives)
            ReadCustomMetadataValue(inf, key, value);
    }

    private static void ReadCustomMetadataValue(InfFile inf, string key, string value)
    {
        if (key.Equals(InstallScopeKey, StringComparison.OrdinalIgnoreCase))
        {
            if (Enum.TryParse<InstallScope>(Unquote(value), ignoreCase: true, out var scope) && Enum.IsDefined(scope))
                inf.Scope = scope;
        }
        else if (key.Equals(AskForInstallScopeKey, StringComparison.OrdinalIgnoreCase))
            inf.AskForInstallScope = Unquote(value) == "1";
        else if (key.Equals(SwitchToSchemeKey, StringComparison.OrdinalIgnoreCase))
            inf.SwitchToScheme = Unquote(value) == "1";
        else if (key.Equals(ArtistKey, StringComparison.OrdinalIgnoreCase))
            inf.Artist = UnescapeCustomString(value);
    }

    private static string? ReadCustomText(ParsedInfSection section, string key)
    {
        var lines = section.Directives
            .Where(directive => directive.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
            .Select(directive => UnescapeCustomString(directive.Value))
            .ToArray();

        return lines.Length == 0 ? null : string.Join('\n', lines);
    }

    private static bool SwitchesActivePointers(ParsedInf parsed)
        => parsed.Sections.Values
            .SelectMany(section => section.RawLines)
            .Select(line => SplitCsvLike(line).Take(2).Select(field => Expand(Unquote(field), parsed.Strings)).ToArray())
            .Any(fields => fields.Length == 2
                && fields[0].Equals("HKCU", StringComparison.OrdinalIgnoreCase)
                && fields[1].Equals(ActivePointersKey, StringComparison.OrdinalIgnoreCase));

    private void LogSkippedEntries(InfFile inf)
    {
        if (inf.SkippedEntries.Count != 0)
            _logger.LogWarning("Skipped {Count} INF cursor entries that could not be mapped: {Entries}", inf.SkippedEntries.Count, string.Join(", ", inf.SkippedEntries));
    }

    private static Dictionary<string, string> ParseSourceDisksNames(ParsedInf parsed)
    {
        var sectionPriority = new[]
        {
            "SourceDisksNames",
            "SourceDisksNames.x86",
            "SourceDisksNames.arm",
            "SourceDisksNames.arm64",
            "SourceDisksNames.amd64",
        };

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var sectionName in sectionPriority)
        {
            if (!parsed.Sections.TryGetValue(sectionName, out var section))
                continue;

            foreach (var directive in section.Directives)
            {
                var diskId = directive.Key.Trim();
                var fields = SplitCsvLike(directive.Value);
                var diskPath = fields.Count > 3
                    ? Expand(Unquote(fields[3]), parsed.Strings).Trim().Trim('\\', '/')
                    : string.Empty;
                result[diskId] = diskPath;
            }
        }

        return result;
    }

    private static Dictionary<string, (string DiskId, string Subdir)> ParseSourceDisksFiles(ParsedInf parsed)
    {
        var sectionPriority = new[]
        {
            "SourceDisksFiles",
            "SourceDisksFiles.x86",
            "SourceDisksFiles.arm",
            "SourceDisksFiles.arm64",
            "SourceDisksFiles.amd64",
        };

        var result = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);

        foreach (var sectionName in sectionPriority)
        {
            if (!parsed.Sections.TryGetValue(sectionName, out var section))
                continue;

            foreach (var directive in section.Directives)
            {
                var filename = directive.Key.Trim();
                var fields = SplitCsvLike(directive.Value);
                var diskId = fields.Count > 0
                    ? Expand(Unquote(fields[0]), parsed.Strings).Trim()
                    : "1";
                var subdir = fields.Count > 1
                    ? Expand(Unquote(fields[1]), parsed.Strings).Trim().Trim('\\', '/')
                    : string.Empty;
                result[filename] = (diskId, subdir);
            }
        }

        return result;
    }

    private static string ResolveRelativePath(string filename, Dictionary<string, string> diskSubdirs, Dictionary<string, (string DiskId, string Subdir)> fileDisks)
    {
        if (string.IsNullOrWhiteSpace(filename))
            return string.Empty;

        var (diskId, perFileSubdir) = fileDisks.TryGetValue(filename, out var entry)
            ? entry
            : ("1", string.Empty);

        var diskPath = diskSubdirs.TryGetValue(diskId, out var dp) ? dp : string.Empty;
        var segments = new[] { diskPath, perFileSubdir, filename }
            .Where(s => !string.IsNullOrWhiteSpace(s));

        return string.Join('\\', segments);
    }

    private static void ReadVersion(ParsedInf parsed, InfFile inf)
    {
        if (!parsed.Sections.TryGetValue("Version", out var versionSection))
            return;

        foreach (var directive in versionSection.Directives)
        {
            var value = Unquote(Expand(directive.Value, parsed.Strings));

            if (directive.Key.Equals("Provider", StringComparison.OrdinalIgnoreCase))
            {
                inf.Provider = value;
            }
            else if (directive.Key.Equals("Signature", StringComparison.OrdinalIgnoreCase))
            {
                inf.Signature = ParseSignature(value);
            }
            else if (directive.Key.Equals("DriverVer", StringComparison.OrdinalIgnoreCase))
            {
                var parts = value.Split(',', 2, StringSplitOptions.TrimEntries);
                if (parts.Length == 2 && Version.TryParse(parts[1], out var version))
                    inf.DriverVer = version;
            }
        }
    }

    private static InfSignature ParseSignature(string value)
        => value.Equals(Constants.WindowsNtSignature, StringComparison.OrdinalIgnoreCase)
            ? InfSignature.WindowsNt
            : InfSignature.Chicago;

    private void ReadAppEntry(ParsedInf parsed, InfFile inf)
    {
        if (!parsed.Sections.TryGetValue(CustomAppDataSection, out var section))
            return;

        inf.AppEntry.IsEnabled = true;
        foreach (var directive in section.Directives)
            ReadAppEntryValue(inf.AppEntry, directive.Key, UnescapeCustomString(directive.Value));
    }

    private void ReadAppEntryValue(AppEntry appEntry, string key, string value)
    {
        if (key.Equals(InfoUrlKey, StringComparison.OrdinalIgnoreCase))
            appEntry.InfoUrl = value;
        else if (key.Equals(HelpUrlKey, StringComparison.OrdinalIgnoreCase))
            appEntry.HelpUrl = value;
        else if (key.Equals(UpdateInfoUrlKey, StringComparison.OrdinalIgnoreCase))
            appEntry.UpdateInfoUrl = value;
        else if (key.Equals(ReadmeUrlKey, StringComparison.OrdinalIgnoreCase))
            appEntry.ReadmeUrl = value;
        else if (key.Equals(NoModifyKey, StringComparison.OrdinalIgnoreCase))
            appEntry.NoModify = value == "1";
        else if (key.Equals(NoRepairKey, StringComparison.OrdinalIgnoreCase))
            appEntry.NoRepair = value == "1";
        else if (key.Equals(IconKey, StringComparison.OrdinalIgnoreCase))
            appEntry.IconAssignmentId = _cursorAssignmentRepository.GetAssignmentFromName(value, CursorAssignmentType.WindowsReg)?.Id;
    }

    private static string UnescapeCustomString(string value)
        => UnescapeInfPercent(Unquote(value).Replace("\"\"", "\""));

    private static bool TryReadSchemeEntry(ParsedInf parsed, CursorAssignment[] assignments, InfFile inf, Dictionary<string, string> diskSubdirs, Dictionary<string, (string DiskId, string Subdir)> fileDisks)
    {
        foreach (var section in parsed.Sections.Values)
        {
            foreach (var rawLine in section.RawLines)
            {
                var fields = SplitCsvLike(rawLine)
                    .Select(x => Expand(Unquote(x), parsed.Strings))
                    .ToArray();

                if (fields.Length < 5)
                    continue;

                var root = fields[0];
                var path = fields[1];
                var valueName = fields[2];
                var data = fields[4];

                if (InstallLayout.FindSchemesKeyScope(root, path) is not { } scope)
                    continue;

                inf.SchemeName = valueName;
                inf.Scope = scope;

                var cursorPaths = SplitCsvLike(data)
                    .Select(x => x.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToArray();

                var usedAssignments = new HashSet<int>();
                for (var i = 0; i < cursorPaths.Length; i++)
                {
                    var assignment = i < assignments.Length ? assignments[i] : null;
                    if (assignment is null)
                    {
                        inf.SkippedEntries.Add($"position {i + 1}");
                        continue;
                    }

                    if (!usedAssignments.Add(assignment.Id))
                    {
                        inf.SkippedEntries.Add($"{assignment.DisplayName} (duplicate)");
                        continue;
                    }

                    inf.Cursors.Add(new InfCursorEntry
                    {
                        Assignment = assignment,
                        SourcePath = ResolveRelativePath(
                            ExtractFilenameFromAbsolutePath(cursorPaths[i]),
                            diskSubdirs, fileDisks)
                    });
                }

                return true;
            }
        }

        return false;
    }

    private bool TryReadCursorEntries(ParsedInf parsed, InfFile inf, Dictionary<string, string> diskSubdirs, Dictionary<string, (string DiskId, string Subdir)> fileDisks)
    {
        var foundAny = false;
        var usedAssignments = new HashSet<int>();

        foreach (var section in parsed.Sections.Values)
        {
            foreach (var rawLine in section.RawLines)
            {
                var fields = SplitCsvLike(rawLine)
                    .Select(x => Expand(Unquote(x), parsed.Strings))
                    .ToArray();

                if (fields.Length < 5)
                    continue;

                var root = fields[0];
                var path = fields[1];
                var valueName = fields[2];
                var data = fields[4];

                if (!root.Equals("HKCU", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!path.Equals(@"Control Panel\Cursors", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (valueName.Length == 0 || valueName.Equals("Scheme Source", StringComparison.OrdinalIgnoreCase))
                    continue;

                var assignment = _cursorAssignmentRepository.GetAssignmentFromName(
                    name: valueName,
                    order: [CursorAssignmentType.WindowsReg, CursorAssignmentType.WindowsInstall, CursorAssignmentType.Name]
                );

                if (assignment is null)
                {
                    inf.SkippedEntries.Add(valueName);
                    continue;
                }

                if (!usedAssignments.Add(assignment.Id))
                {
                    inf.SkippedEntries.Add($"{assignment.DisplayName} (duplicate)");
                    continue;
                }

                var sourcePath = ResolveRelativePath(
                    ExtractFilenameFromAbsolutePath(data),
                    diskSubdirs, fileDisks);
                _logger.LogDebug("Cursor entry: regName={RegName}, sourcePath={SourcePath}", valueName, sourcePath);

                inf.Cursors.Add(new InfCursorEntry
                {
                    Assignment = assignment,
                    SourcePath = sourcePath,
                });

                foundAny = true;
            }
        }

        if (string.IsNullOrWhiteSpace(inf.SchemeName))
        {
            foreach (var kvp in parsed.Strings)
            {
                if (kvp.Key.Contains("scheme", StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(kvp.Value))
                {
                    inf.SchemeName = kvp.Value;
                    break;
                }
            }
        }

        return foundAny;
    }

    private static ParsedInf ParseInf(string content)
    {
        var result = new ParsedInf();
        ParsedInfSection? currentSection = null;

        using var reader = new StringReader(content);
        string? rawLine;

        while ((rawLine = reader.ReadLine()) is not null)
        {
            var line = RemoveComment(rawLine).Trim();

            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                var sectionName = line[1..^1].Trim();

                currentSection = new ParsedInfSection
                {
                    Name = sectionName
                };

                result.Sections[sectionName] = currentSection;
                continue;
            }

            if (currentSection is null)
                continue;

            currentSection.RawLines.Add(line);

            var equalsIndex = line.IndexOf('=');
            if (equalsIndex > 0)
            {
                var key = line[..equalsIndex].Trim();
                var value = line[(equalsIndex + 1)..].Trim();
                currentSection.Directives.Add(new KeyValuePair<string, string>(key, value));
            }
        }

        if (result.Sections.TryGetValue("Strings", out var stringsSection))
        {
            foreach (var directive in stringsSection.Directives)
            {
                result.Strings[directive.Key] = Unquote(directive.Value);
            }
        }

        return result;
    }

    private static string Expand(string value, IReadOnlyDictionary<string, string> strings)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var result = value;

        for (var i = 0; i < 10; i++)
        {
            var changed = false;

            foreach (var kvp in strings)
            {
                var token = $"%{kvp.Key}%";

                if (result.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    result = result.Replace(token, kvp.Value, StringComparison.OrdinalIgnoreCase);
                    changed = true;
                }
            }

            if (!changed)
                break;
        }

        return result;
    }

    private static string RemoveComment(string line)
    {
        if (string.IsNullOrEmpty(line))
            return line;

        var sb = new StringBuilder();
        var inQuotes = false;

        foreach (var c in line)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                sb.Append(c);
                continue;
            }

            if (c == ';' && !inQuotes)
                break;

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static List<string> SplitCsvLike(string input)
    {
        var result = new List<string>();

        if (string.IsNullOrEmpty(input))
            return result;

        var sb = new StringBuilder();
        var inQuotes = false;

        foreach (var c in input)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                sb.Append(c);
                continue;
            }

            if (c == ',' && !inQuotes)
            {
                result.Add(sb.ToString().Trim());
                sb.Clear();
                continue;
            }

            sb.Append(c);
        }

        if (sb.Length > 0)
            result.Add(sb.ToString().Trim());

        return result;
    }

    private static string ExtractFilenameFromAbsolutePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        var value = Unquote(path).Trim().Replace('/', '\\');

        var lastSlash = value.LastIndexOf('\\');
        return lastSlash >= 0 ? value[(lastSlash + 1)..] : value;
    }

    private static string Unquote(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        value = value.Trim();

        return value.Length >= 2 && value[0] == '"' && value[^1] == '"'
            ? value[1..^1]
            : value;
    }

    private sealed class ParsedInf
    {
        public Dictionary<string, ParsedInfSection> Sections { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Strings { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class ParsedInfSection
    {
        public string Name { get; init; } = string.Empty;
        public List<KeyValuePair<string, string>> Directives { get; } = [];
        public List<string> RawLines { get; } = [];
    }

    // ── Serialization ──────────────────────────────────────────────────────────

    public string Serialize(InfFile infFile)
    {
        ArgumentNullException.ThrowIfNull(infFile);

        var schemeName = infFile.SchemeName ?? Constants.DefaultInstallerSchemeName;
        var layout = InstallLayout.For(infFile);
        var installDirectory = $"%{layout.DirectoryId}%\\%CUR_DIR%";
        var withAppEntry = infFile.AppEntry.IsEnabled;

        // Sort entries by assignment order; unassigned entries go last.
        var entries = infFile.Cursors
            .OrderBy(e => e.Assignment?.Order ?? int.MaxValue).ToArray();

        // Canonical ordered list of all 17 Windows cursor slots for positional scheme CSV.
        var allAssignments = _cursorAssignmentRepository.GetAllAssignments()
            .OrderBy(a => a.Order).ToArray();
        var entriesByAssignmentId = entries
            .Where(e => e.Assignment is not null).ToDictionary(e => e.Assignment!.Id);

        // Derive filename and registry name from the actual ICursor, falling back to the slot assignment.
        static string? GetFileName(InfCursorEntry e)
        {
            var assignment = e.Cursor?.Assignment ?? e.Assignment;
            var install = assignment?.WindowsInstall;
            if (string.IsNullOrWhiteSpace(install))
                return null;
            var ext = e.Cursor?.Type == CursorType.ani ? ".ani" : ".cur";
            return install + ext;
        }

        static string? GetRegName(InfCursorEntry e)
            => (e.Cursor?.Assignment ?? e.Assignment)?.WindowsReg;

        var computed = entries.ToDictionary(e => e, e => (FileName: GetFileName(e), RegName: GetRegName(e)));
        var cursorFiles = entries.Select(e => computed[e].FileName).OfType<string>().Distinct().ToArray();
        string[] setupFiles = withAppEntry ? [Constants.DefaultInstallerFileName, Constants.CompressedUninstallerFileName] : [];

        var sb = new StringBuilder();

        var signature = ToInfValue(infFile.Signature);
        var provider = string.IsNullOrWhiteSpace(infFile.Provider)
            ? Constants.DefaultInstallerProvider
            : infFile.Provider;
        var today = DateTime.Now;
        var driverVerDate = today.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
        var driverVerVersion = infFile.DriverVer?.ToString() ?? Constants.DefaultDriverVersion;

        AppendGeneratorSection(sb, GeneratorInfo.Current);
        sb.AppendLine();

        AppendCustomMetadataSection(sb, infFile);
        sb.AppendLine();

        if (withAppEntry)
        {
            AppendCustomAppDataSection(sb, infFile.AppEntry);
            sb.AppendLine();
        }

        // [Version]
        sb.AppendLine("[Version]");
        sb.AppendLine($"signature=\"{InfEscapeStringValue(signature)}\"");
        sb.AppendLine($"DriverVer={driverVerDate},{driverVerVersion}");
        sb.AppendLine("Provider=%PROVIDER%");
        sb.AppendLine();

        // [DefaultInstall]
        sb.AppendLine("[DefaultInstall]");
        sb.AppendLine(withAppEntry ? "CopyFiles = Scheme.Cur, Scheme.Setup" : "CopyFiles = Scheme.Cur");
        sb.AppendLine(withAppEntry ? "AddReg    = Scheme.Reg, Scheme.App" : "AddReg    = Scheme.Reg");
        sb.AppendLine();

        // [DefaultUninstall]
        sb.AppendLine("[DefaultUninstall]");
        sb.AppendLine("DelFiles  = Scheme.Cur");
        sb.AppendLine(withAppEntry ? "DelReg    = Scheme.Unreg, Scheme.AppUnreg" : "DelReg    = Scheme.Unreg");
        sb.AppendLine();

        // [DestinationDirs]
        sb.AppendLine("[DestinationDirs]");
        sb.AppendLine($"Scheme.Cur   = {layout.DirectoryId},\"%CUR_DIR%\"");
        if (withAppEntry)
            sb.AppendLine($"Scheme.Setup = {layout.DirectoryId},\"%CUR_DIR%\"");
        sb.AppendLine();

        // [SourceDisksNames]
        sb.AppendLine("[SourceDisksNames]");
        sb.AppendLine("1 = %DISK_NAME%,,,");
        sb.AppendLine();

        // [SourceDisksFiles]
        sb.AppendLine("[SourceDisksFiles]");
        foreach (var fn in cursorFiles.Concat(setupFiles))
            sb.AppendLine($"{fn} = 1");
        sb.AppendLine();

        AppendFileList(sb, "Scheme.Cur", cursorFiles);
        if (withAppEntry)
            AppendFileList(sb, "Scheme.Setup", [Constants.DefaultInstallerFileName, $"{Constants.UninstallerFileName},{Constants.CompressedUninstallerFileName},,{CopyIgnoringVersionFlag}"]);

        // [Scheme.Reg]
        sb.AppendLine("[Scheme.Reg]");
        if (infFile.SwitchToScheme)
        {
            foreach (var e in entries)
            {
                var regName = computed[e].RegName;
                if (string.IsNullOrWhiteSpace(regName))
                    continue;
                var fn = computed[e].FileName;
                var value = string.IsNullOrEmpty(fn) ? string.Empty : $"{installDirectory}\\{fn}";
                sb.AppendLine($"HKCU,\"Control Panel\\Cursors\",\"{regName}\",,\"{value}\"");
            }
            sb.AppendLine("HKCU,\"Control Panel\\Cursors\",,,\"%SCHEME_NAME%\"");
            sb.AppendLine($"HKCU,\"Control Panel\\Cursors\",\"Scheme Source\",0x00010001,{layout.SchemeSource}");
        }

        // Scheme CSV entry - always 17 positional slots in canonical Windows order.
        // Absent slots emit an empty string so that subsequent slots land in the correct position.
        var schemeValues = allAssignments.Select(a =>
        {
            if (!entriesByAssignmentId.TryGetValue(a.Id, out var e))
                return string.Empty;
            var fn = computed[e].FileName;
            return string.IsNullOrEmpty(fn) ? string.Empty : $"{installDirectory}\\{fn}";
        });
        sb.AppendLine($"{layout.RegistryRoot},\"{layout.SchemesKey}\",\"%SCHEME_NAME%\",,\"{string.Join(',', schemeValues)}\"");
        sb.AppendLine();

        // [Scheme.Unreg]
        sb.AppendLine("[Scheme.Unreg]");
        sb.AppendLine($"{layout.RegistryRoot},\"{layout.SchemesKey}\",\"%SCHEME_NAME%\"");
        sb.AppendLine();

        if (withAppEntry)
        {
            var iconEntry = entries.FirstOrDefault(e => e.Assignment?.Id == infFile.AppEntry.IconAssignmentId && computed[e].FileName is not null)
                ?? entries.FirstOrDefault(e => computed[e].FileName is not null);
            var iconFile = iconEntry is null ? null : computed[iconEntry].FileName;
            AppendAppEntrySections(sb, infFile.AppEntry, infFile.Description, layout, installDirectory, driverVerVersion, today, iconFile, EstimateSizeInKilobytes(entries));
        }

        // [Strings]
        sb.AppendLine("[Strings]");
        sb.AppendLine($"DISK_NAME   = \"{InfEscapeStringValue(schemeName)}\"");
        sb.AppendLine($"SCHEME_NAME = \"{InfEscapeStringValue(schemeName)}\"");
        sb.AppendLine($"CUR_DIR     = \"{InfEscapeStringValue(layout.RelativeDirectory)}\"");
        sb.AppendLine($"PROVIDER    = \"{InfEscapeStringValue(provider)}\"");

        return sb.ToString();
    }

    private static void AppendFileList(StringBuilder sb, string section, IEnumerable<string> files)
    {
        sb.AppendLine($"[{section}]");
        foreach (var file in files)
            sb.AppendLine(file);
        sb.AppendLine();
    }

    private static void AppendAppEntrySections(StringBuilder sb, AppEntry appEntry, string? description, InstallLayout layout, string installDirectory, string version, DateTime installDate, string? iconFile, int sizeInKilobytes)
    {
        var key = $"{layout.RegistryRoot},\"{layout.AppKey}\"";

        sb.AppendLine("[Scheme.App]");
        AppendRegistryString(sb, key, "DisplayName", "%SCHEME_NAME%");
        AppendRegistryString(sb, key, "DisplayVersion", version);
        AppendRegistryString(sb, key, "Publisher", "%PROVIDER%");
        AppendRegistryString(sb, key, "InstallDate", installDate.ToString(Constants.InstallDateFormat, CultureInfo.InvariantCulture));
        AppendRegistryString(sb, key, "InstallLocation", installDirectory);
        AppendRegistryString(sb, key, "UninstallString", $"\"{installDirectory}\\{Constants.UninstallerFileName}\"");
        AppendRegistryString(sb, key, "QuietUninstallString", $"\"{installDirectory}\\{Constants.UninstallerFileName}\" {Constants.QuietSwitch}");
        if (iconFile is not null)
            AppendRegistryString(sb, key, "DisplayIcon", $"{installDirectory}\\{iconFile}");
        if (!string.IsNullOrWhiteSpace(description))
            AppendRegistryString(sb, key, "Comments", EscapeInfPercent(ToSingleParagraph(description)));
        AppendRegistryLink(sb, key, "URLInfoAbout", appEntry.InfoUrl);
        AppendRegistryLink(sb, key, "HelpLink", appEntry.HelpUrl);
        AppendRegistryLink(sb, key, "URLUpdateInfo", appEntry.UpdateInfoUrl);
        AppendRegistryLink(sb, key, "Readme", appEntry.ReadmeUrl);
        AppendRegistryNumber(sb, key, "EstimatedSize", sizeInKilobytes);
        AppendRegistryNumber(sb, key, "NoModify", appEntry.NoModify ? 1 : 0);
        AppendRegistryNumber(sb, key, "NoRepair", appEntry.NoRepair ? 1 : 0);
        sb.AppendLine();

        sb.AppendLine("[Scheme.AppUnreg]");
        sb.AppendLine(key);
        sb.AppendLine();
    }

    private static void AppendRegistryString(StringBuilder sb, string key, string valueName, string value)
        => sb.AppendLine($"{key},\"{valueName}\",,\"{InfEscapeStringValue(value)}\"");

    private static void AppendRegistryLink(StringBuilder sb, string key, string valueName, string? link)
    {
        if (!string.IsNullOrWhiteSpace(link))
            AppendRegistryString(sb, key, valueName, EscapeInfPercent(link.Trim()));
    }

    private static string ToSingleParagraph(string text) => Regex.Replace(text, @"\s+", " ").Trim();

    private static void AppendRegistryNumber(StringBuilder sb, string key, string valueName, int value)
        => sb.AppendLine($"{key},\"{valueName}\",0x00010001,{value}");

    private static int EstimateSizeInKilobytes(IEnumerable<InfCursorEntry> entries)
    {
        var bytes = entries.Sum(e => (long)(e.Cursor?.CursorBytes.Length ?? 0));
        return (int)Math.Max(1, (bytes + 1023) / 1024);
    }

    private static string EscapeInfPercent(string value) => value.Replace("%", "%%");

    private static string UnescapeInfPercent(string value) => value.Replace("%%", "%");

    private static void AppendGeneratorSection(StringBuilder sb, GeneratorInfo generator)
    {
        sb.AppendLine($"[{CustomGeneratorSection}]");
        sb.AppendLine($"GeneratorName=\"{InfEscapeStringValue(generator.Name)}\"");
        sb.AppendLine($"GeneratorVersion=\"{InfEscapeStringValue(generator.Version)}\"");
        sb.AppendLine($"GeneratorAuthor=\"{InfEscapeStringValue(generator.Author)}\"");
        sb.AppendLine($"GeneratorSource=\"{InfEscapeStringValue(generator.Source)}\"");
    }

    private static void AppendCustomMetadataSection(StringBuilder sb, InfFile infFile)
    {
        sb.AppendLine($"[{CustomMetadataSection}]");
        sb.AppendLine($"{InstallScopeKey}=\"{infFile.Scope}\"");
        sb.AppendLine($"{AskForInstallScopeKey}={(infFile.AskForInstallScope ? 1 : 0)}");
        sb.AppendLine($"{SwitchToSchemeKey}={(infFile.SwitchToScheme ? 1 : 0)}");
        AppendCustomText(sb, DescriptionKey, infFile.Description);
        AppendCustomString(sb, ArtistKey, infFile.Artist);
        AppendCustomText(sb, LicenseKey, infFile.License);
    }

    private void AppendCustomAppDataSection(StringBuilder sb, AppEntry appEntry)
    {
        sb.AppendLine($"[{CustomAppDataSection}]");
        AppendCustomString(sb, InfoUrlKey, appEntry.InfoUrl);
        AppendCustomString(sb, HelpUrlKey, appEntry.HelpUrl);
        AppendCustomString(sb, UpdateInfoUrlKey, appEntry.UpdateInfoUrl);
        AppendCustomString(sb, ReadmeUrlKey, appEntry.ReadmeUrl);
        sb.AppendLine($"{NoModifyKey}={(appEntry.NoModify ? 1 : 0)}");
        sb.AppendLine($"{NoRepairKey}={(appEntry.NoRepair ? 1 : 0)}");
        var icon = _cursorAssignmentRepository.GetAllAssignments().FirstOrDefault(assignment => assignment.Id == appEntry.IconAssignmentId);
        AppendCustomString(sb, IconKey, icon?.WindowsReg);
    }

    private static void AppendCustomString(StringBuilder sb, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            sb.AppendLine($"{key}=\"{InfEscapeStringValue(EscapeInfPercent(value.Trim()))}\"");
    }

    private static void AppendCustomText(StringBuilder sb, string key, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        foreach (var line in text.ReplaceLineEndings("\n").Trim('\n').TrimEnd().Split('\n'))
            sb.AppendLine($"{key}=\"{InfEscapeStringValue(EscapeInfPercent(line.TrimEnd()))}\"");
    }

    private static string ToInfValue(InfSignature signature) => signature switch
    {
        InfSignature.Chicago => Constants.ChicagoSignature,
        InfSignature.WindowsNt => Constants.WindowsNtSignature,
        _ => throw new NotSupportedException($"Unsupported INF signature: {signature}"),
    };

    private static string InfEscapeStringValue(string value)
        => value.ReplaceLineEndings(" ").Replace("\"", "\"\"");
}
