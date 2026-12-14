using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Cursor_Installer_Creator.Setup;

internal static class DialogLinks
{
    private const string LinkTagStart = "<a";
    private const string NeutralizedLinkTagStart = "<\u200Ba";

    private static readonly Regex WebAddress = new(@"https?://[^\s<>""]*[^\s<>"".,;:!?)\]]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string? Linkify(string? text)
    {
        if (text is null)
            return null;

        var plain = Regex.Replace(text, Regex.Escape(LinkTagStart), NeutralizedLinkTagStart, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return WebAddress.Replace(plain, match => $"<a href=\"{match.Value}\">{match.Value}</a>");
    }

    public static void Open(IntPtr address)
    {
        var text = Marshal.PtrToStringUni(address);
        if (Uri.TryCreate(text, UriKind.Absolute, out var link) && (link.Scheme == Uri.UriSchemeHttp || link.Scheme == Uri.UriSchemeHttps))
            ProcessLauncher.OpenLink(link);
    }
}
