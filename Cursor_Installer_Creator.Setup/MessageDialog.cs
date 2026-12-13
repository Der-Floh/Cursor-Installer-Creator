using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class MessageDialog
{
    public static void ShowError(string title, string instruction, string message)
        => Show(title, instruction, message, ComCtl32.TdErrorIcon);

    public static void ShowInformation(string title, string instruction, string message)
        => Show(title, instruction, message, IntPtr.Zero);

    private static void Show(string title, string instruction, string message, IntPtr icon)
    {
        var config = new ComCtl32.TaskDialogConfig
        {
            Size = ComCtl32.TaskDialogConfigSize,
            Flags = ComCtl32.TdfAllowDialogCancellation,
            CommonButtons = ComCtl32.TdcbfCloseButton,
            WindowTitle = title,
            MainIcon = icon,
            MainInstruction = instruction,
            Content = message,
        };

        ComCtl32.TaskDialogIndirect(ref config, out _, IntPtr.Zero, IntPtr.Zero);
    }
}
