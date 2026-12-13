using Cursor_Installer_Creator.Uninstaller.Interop;

namespace Cursor_Installer_Creator.Uninstaller;

internal static class ErrorDialog
{
    public static void Show(string title, string instruction, string message)
    {
        var config = new ComCtl32.TaskDialogConfig
        {
            Size = ComCtl32.TaskDialogConfigSize,
            Flags = ComCtl32.TdfAllowDialogCancellation,
            CommonButtons = ComCtl32.TdcbfCloseButton,
            WindowTitle = title,
            MainIcon = ComCtl32.TdErrorIcon,
            MainInstruction = instruction,
            Content = message,
        };

        ComCtl32.TaskDialogIndirect(ref config, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
    }
}
