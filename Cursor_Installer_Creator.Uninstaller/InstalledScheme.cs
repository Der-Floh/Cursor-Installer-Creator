using System.Text;

namespace Cursor_Installer_Creator.Uninstaller;

internal sealed class InstalledScheme
{
    private const string InfFileName = "install.inf";
    private const string StringsSection = "Strings";
    private const string UnregisterSection = "Scheme.Unreg";
    private const string SchemeNameKey = "SCHEME_NAME";
    private const string MachineRoot = "HKLM";

    private InstalledScheme(string installDirectory, string name, bool allUsers)
    {
        InstallDirectory = installDirectory;
        Name = name;
        AllUsers = allUsers;
    }

    public string InstallDirectory { get; }

    public string Name { get; }

    public bool AllUsers { get; }

    public string InfPath => Path.Combine(InstallDirectory, InfFileName);

    public static InstalledScheme Load(string installDirectory)
    {
        if (string.IsNullOrWhiteSpace(installDirectory))
            throw new ArgumentException("The install folder is required.", nameof(installDirectory));

        var infPath = Path.Combine(installDirectory, InfFileName);
        if (!File.Exists(infPath))
            throw new FileNotFoundException($"{installDirectory} has no {InfFileName}, so there's no scheme to uninstall.", infPath);

        string? name = null;
        var allUsers = false;
        var section = string.Empty;
        foreach (var line in File.ReadLines(infPath, Encoding.Default).Select(line => line.Trim()))
        {
            if (IsSectionHeader(line))
                section = line.Substring(1, line.Length - 2).Trim();
            else if (IsSection(section, StringsSection) && TryReadValue(line, SchemeNameKey, out var value))
                name = value;
            else if (IsSection(section, UnregisterSection) && line.Length > 0)
                allUsers = line.StartsWith(MachineRoot, StringComparison.OrdinalIgnoreCase);
        }

        if (name is null || name.Length == 0)
            throw new InvalidDataException($"The {InfFileName} in {installDirectory} doesn't name a cursor scheme.");

        return new InstalledScheme(installDirectory, name, allUsers);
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
