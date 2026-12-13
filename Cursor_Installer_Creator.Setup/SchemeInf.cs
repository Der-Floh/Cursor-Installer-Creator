using System.Text;

namespace Cursor_Installer_Creator.Setup;

internal sealed class SchemeInf
{
    private const string InfFileName = "install.inf";
    private const string AllUsersInfFileName = "install-allusers.inf";
    private const string CurrentUserInfFileName = "install-currentuser.inf";
    private const string StringsSection = "Strings";
    private const string MetadataSection = "CustomMetadata";
    private const string RegisterSection = "Scheme.Reg";
    private const string UnregisterSection = "Scheme.Unreg";
    private const string AppEntrySection = "Scheme.App";
    private const string SchemeNameKey = "SCHEME_NAME";
    private const string ProviderKey = "PROVIDER";
    private const string AskForInstallScopeKey = "AskForInstallScope";
    private const string SwitchToSchemeKey = "SwitchToScheme";
    private const string DescriptionKey = "Description";
    private const string ArtistKey = "Artist";
    private const string LicenseKey = "License";
    private const string MachineRoot = "HKLM";
    private const string SchemesKeySuffix = @"\Cursors\Schemes";
    private const int RegistryDataField = 4;

    private SchemeInf(string folder, string name)
    {
        Folder = folder;
        Name = name;
    }

    public string Folder { get; }

    public string Name { get; }

    public string? Provider { get; private set; }

    public bool AllUsers { get; private set; }

    public bool HasAppEntry { get; private set; }

    public bool CanChooseScope { get; private set; }

    public bool SwitchToScheme { get; private set; }

    public string? Description { get; private set; }

    public string? Artist { get; private set; }

    public string? License { get; private set; }

    public string? IconPath { get; private set; }

    public string InfPath => Path.Combine(Folder, InfFileName);

    public static SchemeInf Load(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("The scheme folder is required.", nameof(folder));

        var infPath = Path.Combine(folder, InfFileName);
        if (!File.Exists(infPath))
            throw new FileNotFoundException($"There's no {InfFileName} in {folder}.", infPath);

        var sections = ReadSections(infPath);
        var strings = GetSection(sections, StringsSection);
        var metadata = GetSection(sections, MetadataSection);
        var name = ReadValues(strings, SchemeNameKey).LastOrDefault();
        if (name is null || name.Length == 0)
            throw new InvalidDataException($"The {InfFileName} in {folder} doesn't name a cursor scheme.");

        var allUsers = GetSection(sections, UnregisterSection).Any(line => line.StartsWith(MachineRoot, StringComparison.OrdinalIgnoreCase));
        return new SchemeInf(folder, name)
        {
            Provider = ReadValues(strings, ProviderKey).LastOrDefault(),
            AllUsers = allUsers,
            HasAppEntry = sections.ContainsKey(AppEntrySection),
            CanChooseScope = ReadValues(metadata, AskForInstallScopeKey).LastOrDefault() == "1" && File.Exists(Path.Combine(folder, allUsers ? CurrentUserInfFileName : AllUsersInfFileName)),
            SwitchToScheme = ReadValues(metadata, SwitchToSchemeKey).LastOrDefault() != "0",
            Description = ReadText(metadata, DescriptionKey),
            Artist = ReadValues(metadata, ArtistKey).LastOrDefault(),
            License = ReadText(metadata, LicenseKey),
            IconPath = FindFirstPointerFile(GetSection(sections, RegisterSection)) is { } pointerFile ? Path.Combine(folder, pointerFile) : null,
        };
    }

    public SchemeInf WithScope(bool allUsers)
    {
        if (allUsers == AllUsers)
            return this;

        if (!CanChooseScope)
            throw new InvalidOperationException(DialogText.FixedScope(this));

        File.Copy(Path.Combine(Folder, allUsers ? AllUsersInfFileName : CurrentUserInfFileName), InfPath, overwrite: true);
        return Load(Folder);
    }

    private static Dictionary<string, List<string>> ReadSections(string infPath)
    {
        var sections = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var lines = new List<string>();
        foreach (var line in File.ReadLines(infPath, Encoding.Default).Select(line => line.Trim()).Where(line => line.Length > 0 && line[0] != ';'))
        {
            if (line[0] == '[' && line[line.Length - 1] == ']')
            {
                var name = line.Substring(1, line.Length - 2).Trim();
                if (!sections.TryGetValue(name, out var section))
                {
                    section = [];
                    sections[name] = section;
                }

                lines = section;
            }
            else
            {
                lines.Add(line);
            }
        }

        return sections;
    }

    private static IReadOnlyList<string> GetSection(Dictionary<string, List<string>> sections, string name)
        => sections.TryGetValue(name, out var lines) ? lines : [];

    private static IEnumerable<string> ReadValues(IEnumerable<string> lines, string key)
    {
        foreach (var line in lines)
        {
            var separator = line.IndexOf('=');
            if (separator > 0 && string.Equals(line.Substring(0, separator).Trim(), key, StringComparison.OrdinalIgnoreCase))
                yield return Unescape(line.Substring(separator + 1).Trim());
        }
    }

    private static string? ReadText(IEnumerable<string> lines, string key)
    {
        var values = ReadValues(lines, key).ToList();
        return values.Count == 0 ? null : string.Join(Environment.NewLine, values);
    }

    private static string? FindFirstPointerFile(IEnumerable<string> registerLines)
    {
        var schemeData = registerLines
            .Select(SplitFields)
            .FirstOrDefault(fields => fields.Count > RegistryDataField && Unescape(fields[1]).EndsWith(SchemesKeySuffix, StringComparison.OrdinalIgnoreCase));

        var firstPointer = schemeData is null ? null : Unescape(schemeData[RegistryDataField]).Split(',').FirstOrDefault(path => path.Trim().Length > 0);
        return firstPointer is null ? null : Path.GetFileName(firstPointer.Trim());
    }

    private static List<string> SplitFields(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        foreach (var character in line)
        {
            if (character == '"')
                quoted = !quoted;

            if (character == ',' && !quoted)
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
            }
            else
            {
                field.Append(character);
            }
        }

        fields.Add(field.ToString().Trim());
        return fields;
    }

    private static string Unescape(string value)
        => value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"'
            ? value.Substring(1, value.Length - 2).Replace("\"\"", "\"").Replace("%%", "%")
            : value;
}
