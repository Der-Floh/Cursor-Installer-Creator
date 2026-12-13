namespace Cursor_Installer_Creator.Data;

public sealed record GeneratorInfo(string Name, string Version, string Author, string Source)
{
    public static GeneratorInfo Current { get; } = new(Constants.AppName, Constants.AppVersion, Constants.AppAuthor, Constants.GithubRepoUrl);
}
