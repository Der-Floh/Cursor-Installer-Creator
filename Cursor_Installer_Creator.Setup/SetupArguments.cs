namespace Cursor_Installer_Creator.Setup;

internal sealed class SetupArguments
{
    private const string ElevatedSwitch = "elevated";
    private const string QuietSwitch = "quiet";
    private const string AllUsersSwitch = "allusers";
    private const string CurrentUserSwitch = "currentuser";

    private static readonly string[] QuietSwitches = [QuietSwitch, "q", "silent", "s"];
    private static readonly string[] HelpSwitches = ["?", "h", "help"];

    private readonly List<string> _unrecognized = [];

    private SetupArguments()
    {
    }

    public bool Quiet { get; private set; }

    public bool ShowHelp { get; private set; }

    public bool Elevated { get; private set; }

    public bool? AllUsers { get; private set; }

    public IReadOnlyList<string> Unrecognized => _unrecognized;

    public static SetupArguments Parse(IEnumerable<string> args)
    {
        if (args is null)
            throw new ArgumentNullException(nameof(args));

        var arguments = new SetupArguments();
        foreach (var argument in args)
            arguments.Apply(argument);

        return arguments;
    }

    public string ToElevatedCommandLine(bool? allUsers)
    {
        List<string> switches = ["/" + ElevatedSwitch];
        if (Quiet)
            switches.Add("/" + QuietSwitch);
        if (allUsers is bool everyone)
            switches.Add("/" + (everyone ? AllUsersSwitch : CurrentUserSwitch));

        return string.Join(" ", switches);
    }

    private void Apply(string argument)
    {
        var name = ToSwitchName(argument);
        if (QuietSwitches.Contains(name, StringComparer.Ordinal))
            Quiet = true;
        else if (HelpSwitches.Contains(name, StringComparer.Ordinal))
            ShowHelp = true;
        else if (name == ElevatedSwitch)
            Elevated = true;
        else if (name == AllUsersSwitch)
            AllUsers = true;
        else if (name == CurrentUserSwitch)
            AllUsers = false;
        else
            _unrecognized.Add(argument);
    }

    private static string? ToSwitchName(string argument)
    {
        var trimmed = argument.Trim();
        if (trimmed.Length < 2 || (trimmed[0] != '/' && trimmed[0] != '-'))
            return null;

        return trimmed.TrimStart('/', '-').ToLowerInvariant();
    }
}
