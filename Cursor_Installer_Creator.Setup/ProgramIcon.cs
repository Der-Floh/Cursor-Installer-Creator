using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class ProgramIcon
{
    private static readonly Lazy<(IntPtr Large, IntPtr Small)> Icons = new(LoadIcons);

    public static void ShowOnWindow(IntPtr window)
    {
        var (large, small) = Icons.Value;
        if (large != IntPtr.Zero)
            User32.SendMessage(window, User32.WmSetIcon, (IntPtr)User32.IconBig, large);
        if (small != IntPtr.Zero)
            User32.SendMessage(window, User32.WmSetIcon, (IntPtr)User32.IconSmall, small);
    }

    private static (IntPtr Large, IntPtr Small) LoadIcons()
    {
        Shell32.ExtractIconEx(typeof(ProgramIcon).Assembly.Location, 0, out var large, out var small, 1);
        return (large, small);
    }
}
