namespace Cursor_Installer_Creator.Extensions;

public static class VersionExtensions
{
    public static Version ToReleaseVersion(this Version version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
    }
}
