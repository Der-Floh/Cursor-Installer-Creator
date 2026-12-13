using System.Globalization;

namespace Cursor_Installer_Creator.Uninstaller;

internal sealed class RunArguments(string installDirectory, int launcherProcessId)
{
    private const string RunSwitch = "/run";

    public string InstallDirectory { get; } = installDirectory ?? throw new ArgumentNullException(nameof(installDirectory));

    public int LauncherProcessId { get; } = launcherProcessId;

    public static RunArguments? Parse(string[] args)
        => args.Length == 3
            && string.Equals(args[0], RunSwitch, StringComparison.Ordinal)
            && int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out var launcherProcessId)
                ? new RunArguments(args[1], launcherProcessId)
                : null;

    public override string ToString()
        => $"{RunSwitch} \"{InstallDirectory}\" {LauncherProcessId.ToString(CultureInfo.InvariantCulture)}";
}
