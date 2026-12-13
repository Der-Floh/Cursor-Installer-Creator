using System.Runtime.InteropServices;

using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal sealed class ConfirmDialog
{
    private const int ConfirmButtonId = 100;
    private const int JustForMeButtonId = 200;
    private const int ForEveryoneButtonId = 201;

    private readonly SchemeInf _scheme;
    private readonly IntPtr _icon;
    private readonly bool _isElevated = Elevation.IsElevated;
    private readonly ComCtl32.TaskDialogCallback _callback;
    private bool _allUsers;

    public ConfirmDialog(SchemeInf scheme, bool allUsers, IntPtr icon)
    {
        _scheme = scheme ?? throw new ArgumentNullException(nameof(scheme));
        _allUsers = allUsers;
        _icon = icon;
        _callback = OnNotification;
    }

    private bool RequiresElevation => _allUsers && !_isElevated;

    public bool? Show()
    {
        using var buttons = new TaskDialogButtons([new ComCtl32.TaskDialogButton { Id = ConfirmButtonId, Text = DialogText.InstallButton }]);
        using var scopes = _scheme.CanChooseScope
            ? new TaskDialogButtons([new ComCtl32.TaskDialogButton { Id = JustForMeButtonId, Text = DialogText.JustForMe }, new ComCtl32.TaskDialogButton { Id = ForEveryoneButtonId, Text = DialogText.ForEveryone }])
            : null;
        var credits = DialogText.Credits(_scheme);
        var config = new ComCtl32.TaskDialogConfig
        {
            Size = ComCtl32.TaskDialogConfigSize,
            Flags = ComCtl32.TdfAllowDialogCancellation | ComCtl32.TdfEnableHyperlinks,
            CommonButtons = ComCtl32.TdcbfCancelButton,
            WindowTitle = DialogText.InstallTitle(_scheme.Name),
            MainInstruction = DialogText.InstallQuestion(_scheme.Name),
            Content = DialogLinks.Linkify(DialogText.InstallDetails(_scheme, _allUsers, RequiresElevation)),
            ButtonCount = buttons.Count,
            Buttons = buttons.Pointer,
            DefaultButton = ConfirmButtonId,
            RadioButtonCount = scopes?.Count ?? 0,
            RadioButtons = scopes?.Pointer ?? IntPtr.Zero,
            DefaultRadioButton = _allUsers ? ForEveryoneButtonId : JustForMeButtonId,
            ExpandedInformation = DialogLinks.Linkify(credits),
            ExpandedControlText = credits is null ? null : DialogText.HideCredits,
            CollapsedControlText = credits is null ? null : DialogText.ShowCredits,
            Callback = _callback,
        };
        SchemeIcon.ApplyTo(ref config, _icon);

        Marshal.ThrowExceptionForHR(ComCtl32.TaskDialogIndirect(ref config, out var pressedButton, out var selectedScope, IntPtr.Zero));
        if (pressedButton != ConfirmButtonId)
            return null;

        return scopes is null ? _allUsers : selectedScope == ForEveryoneButtonId;
    }

    private int OnNotification(IntPtr window, uint notification, IntPtr wParam, IntPtr lParam, IntPtr referenceData)
    {
        switch (notification)
        {
            case ComCtl32.TdnCreated:
                SchemeIcon.ShowOnWindow(window, _icon);
                UpdateShield(window);
                break;
            case ComCtl32.TdnRadioButtonClicked:
                _allUsers = wParam.ToInt32() == ForEveryoneButtonId;
                UpdateShield(window);
                break;
            case ComCtl32.TdnHyperlinkClicked:
                DialogLinks.Open(lParam);
                break;
        }

        return ComCtl32.SOk;
    }

    private void UpdateShield(IntPtr window)
        => User32.SendMessage(window, ComCtl32.TdmSetButtonElevationRequiredState, (IntPtr)ConfirmButtonId, (IntPtr)(RequiresElevation ? 1 : 0));
}
