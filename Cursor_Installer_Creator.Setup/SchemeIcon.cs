using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class SchemeIcon
{
    public static IntPtr Load(string? path)
    {
        if (path is null || !File.Exists(path))
            return IntPtr.Zero;

        var size = User32.GetSystemMetrics(User32.SmCxIcon);
        return User32.LoadImage(IntPtr.Zero, path, User32.ImageCursor, size, size, User32.LrLoadFromFile);
    }

    public static void ApplyTo(ref ComCtl32.TaskDialogConfig config, IntPtr icon)
    {
        if (icon == IntPtr.Zero)
            return;

        config.Flags |= ComCtl32.TdfUseHiconMain;
        config.MainIcon = icon;
    }

    public static void ShowOnWindow(IntPtr window, IntPtr icon)
    {
        if (icon == IntPtr.Zero)
            return;

        User32.SendMessage(window, User32.WmSetIcon, (IntPtr)User32.IconBig, icon);
        User32.SendMessage(window, User32.WmSetIcon, (IntPtr)User32.IconSmall, icon);
    }
}
