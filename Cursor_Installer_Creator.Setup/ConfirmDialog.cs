using System.Runtime.InteropServices;

using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal sealed class ConfirmDialog
{
    private const int ConfirmButtonId = 100;

    private readonly string _title;
    private readonly string _instruction;
    private readonly string _content;
    private readonly string _confirmText;
    private readonly bool _requiresElevation;
    private readonly ComCtl32.TaskDialogCallback _callback;

    public ConfirmDialog(string title, string instruction, string content, string confirmText, bool requiresElevation)
    {
        _title = title ?? throw new ArgumentNullException(nameof(title));
        _instruction = instruction ?? throw new ArgumentNullException(nameof(instruction));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _confirmText = confirmText ?? throw new ArgumentNullException(nameof(confirmText));
        _requiresElevation = requiresElevation;
        _callback = OnNotification;
    }

    public bool Show()
    {
        using var buttons = new TaskDialogButtons([new ComCtl32.TaskDialogButton { Id = ConfirmButtonId, Text = _confirmText }]);
        var config = new ComCtl32.TaskDialogConfig
        {
            Size = ComCtl32.TaskDialogConfigSize,
            Flags = ComCtl32.TdfAllowDialogCancellation,
            CommonButtons = ComCtl32.TdcbfCancelButton,
            WindowTitle = _title,
            MainInstruction = _instruction,
            Content = _content,
            ButtonCount = buttons.Count,
            Buttons = buttons.Pointer,
            DefaultButton = ConfirmButtonId,
            Callback = _callback,
        };

        Marshal.ThrowExceptionForHR(ComCtl32.TaskDialogIndirect(ref config, out var pressedButton, IntPtr.Zero, IntPtr.Zero));
        return pressedButton == ConfirmButtonId;
    }

    private int OnNotification(IntPtr window, uint notification, IntPtr wParam, IntPtr lParam, IntPtr referenceData)
    {
        if (notification == ComCtl32.TdnCreated && _requiresElevation)
            User32.SendMessage(window, ComCtl32.TdmSetButtonElevationRequiredState, (IntPtr)ConfirmButtonId, (IntPtr)1);

        return ComCtl32.SOk;
    }
}
