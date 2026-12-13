using System.Text;

namespace Cursor_Installer_Creator.Setup;

internal sealed class SchemeInf
{
    private const string InfFileName = "install.inf";
    private const string StringsSection = "Strings";
    private const string UnregisterSection = "Scheme.Unreg";
    private const string AppEntrySection = "Scheme.App";
    private const string SchemeNameKey = "SCHEME_NAME";
    private const string ProviderKey = "PROVIDER";
    private const string MachineRoot = "HKLM";

    private SchemeInf(string folder, string name, string? provider, bool allUsers, bool hasAppEntry)
    {
        Folder = folder;
        Name = name;
        Provider = provider;
        AllUsers = allUsers;
        HasAppEntry = hasAppEntry;
    }

    public string Folder { get; }

    public string Name { get; }

    public string? Provider { get; }

    public bool AllUsers { get; }

    public bool HasAppEntry { get; }

    public string InfPath => Path.Combine(Folder, InfFileName);

    public static SchemeInf Load(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("The scheme folder is required.", nameof(folder));

        var infPath = Path.Combine(folder, InfFileName);
        if (!File.Exists(infPath))
            throw new FileNotFoundException($"There's no {InfFileName} in {folder}.", infPath);

        string? name = null;
        string? provider = null;
        var allUsers = false;
        var hasAppEntry = false;
        var section = string.Empty;
        foreach (var line in File.ReadLines(infPath, Encoding.Default).Select(line => line.Trim()))
        {
            if (IsSectionHeader(line))
            {
                section = line.Substring(1, line.Length - 2).Trim();
                hasAppEntry |= IsSection(section, AppEntrySection);
            }
            else if (IsSection(section, StringsSection) && TryReadValue(line, SchemeNameKey, out var schemeName))
                name = schemeName;
            else if (IsSection(section, StringsSection) && TryReadValue(line, ProviderKey, out var providerName))
                provider = providerName;
            else if (IsSection(section, UnregisterSection) && line.Length > 0)
                allUsers = line.StartsWith(MachineRoot, StringComparison.OrdinalIgnoreCase);
        }

        if (name is null || name.Length == 0)
            throw new InvalidDataException($"The {InfFileName} in {folder} doesn't name a cursor scheme.");

        return new SchemeInf(folder, name, provider, allUsers, hasAppEntry);
    }

    private static bool IsSectionHeader(string line)
        => line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal);

    private static bool IsSection(string section, string expected)
        => string.Equals(section, expected, StringComparison.OrdinalIgnoreCase);

    private static bool TryReadValue(string line, string key, out string value)
    {
        value = string.Empty;
        var separator = line.IndexOf('=');
        if (separator < 0 || !string.Equals(line.Substring(0, separator).Trim(), key, StringComparison.OrdinalIgnoreCase))
            return false;

        value = Unquote(line.Substring(separator + 1).Trim());
        return true;
    }

    private static string Unquote(string value)
        => value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"'
            ? value.Substring(1, value.Length - 2).Replace("\"\"", "\"")
            : value;
}
