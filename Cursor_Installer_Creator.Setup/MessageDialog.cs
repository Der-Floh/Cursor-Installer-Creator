using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal static class MessageDialog
{
    private const int ExtraButtonId = 100;

    public static void ShowError(string title, string instruction, string message)
    {
        ComCtl32.TaskDialogCallback callback = ShowProgramIcon;
        var config = CreateConfig(title, instruction, message);
        config.MainIcon = ComCtl32.TdErrorIcon;
        config.Callback = callback;
        ComCtl32.TaskDialogIndirect(ref config, out _, out _, IntPtr.Zero);
        GC.KeepAlive(callback);
    }

    public static bool ShowInformation(string title, string instruction, string message, IntPtr icon, string? extraButton = null)
    {
        using var buttons = extraButton is null ? null : new TaskDialogButtons([new ComCtl32.TaskDialogButton { Id = ExtraButtonId, Text = extraButton }]);
        ComCtl32.TaskDialogCallback callback = ShowProgramIcon;

        var config = CreateConfig(title, instruction, message);
        config.ButtonCount = buttons?.Count ?? 0;
        config.Buttons = buttons?.Pointer ?? IntPtr.Zero;
        config.Callback = callback;
        SchemeIcon.ApplyTo(ref config, icon);

        ComCtl32.TaskDialogIndirect(ref config, out var pressedButton, out _, IntPtr.Zero);
        GC.KeepAlive(callback);
        return pressedButton == ExtraButtonId;
    }

    private static int ShowProgramIcon(IntPtr window, uint notification, IntPtr wParam, IntPtr lParam, IntPtr referenceData)
    {
        if (notification == ComCtl32.TdnCreated)
            ProgramIcon.ShowOnWindow(window);

        return ComCtl32.SOk;
    }

    private static ComCtl32.TaskDialogConfig CreateConfig(string title, string instruction, string message) => new()
    {
        Size = ComCtl32.TaskDialogConfigSize,
        Flags = ComCtl32.TdfAllowDialogCancellation,
        CommonButtons = ComCtl32.TdcbfCloseButton,
        WindowTitle = title,
        MainInstruction = instruction,
        Content = message,
    };
}
