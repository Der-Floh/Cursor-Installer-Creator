using System.Runtime.InteropServices;

namespace Cursor_Installer_Creator.Setup.Interop;

internal static class ComCtl32
{
    public const uint TdfEnableHyperlinks = 0x0001;
    public const uint TdfUseHiconMain = 0x0002;
    public const uint TdfAllowDialogCancellation = 0x0008;
    public const uint TdfShowMarqueeProgressBar = 0x0400;
    public const uint TdfCallbackTimer = 0x0800;
    public const uint TdcbfCancelButton = 0x0008;
    public const uint TdcbfCloseButton = 0x0020;
    public const uint TdnCreated = 0;
    public const uint TdnButtonClicked = 2;
    public const uint TdnHyperlinkClicked = 3;
    public const uint TdnTimer = 4;
    public const uint TdnRadioButtonClicked = 6;
    public const uint TdmClickButton = WmUser + 102;
    public const uint TdmSetProgressBarMarquee = WmUser + 107;
    public const uint TdmEnableButton = WmUser + 111;
    public const uint TdmSetButtonElevationRequiredState = WmUser + 115;
    public const int IdCancel = 2;
    public const int SOk = 0;
    public const int SFalse = 1;

    public static readonly IntPtr TdErrorIcon = new(0xFFFE);
    public static readonly uint TaskDialogConfigSize = (uint)Marshal.SizeOf(typeof(TaskDialogConfig));

    private const uint WmUser = 0x0400;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    public delegate int TaskDialogCallback(IntPtr window, uint notification, IntPtr wParam, IntPtr lParam, IntPtr referenceData);

    [DllImport("comctl32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    public static extern int TaskDialogIndirect(ref TaskDialogConfig config, out int button, out int radioButton, IntPtr verificationFlagChecked);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    public struct TaskDialogConfig
    {
        public uint Size;
        public IntPtr Parent;
        public IntPtr Instance;
        public uint Flags;
        public uint CommonButtons;
        public string? WindowTitle;
        public IntPtr MainIcon;
        public string? MainInstruction;
        public string? Content;
        public uint ButtonCount;
        public IntPtr Buttons;
        public int DefaultButton;
        public uint RadioButtonCount;
        public IntPtr RadioButtons;
        public int DefaultRadioButton;
        public string? VerificationText;
        public string? ExpandedInformation;
        public string? ExpandedControlText;
        public string? CollapsedControlText;
        public IntPtr FooterIcon;
        public string? Footer;
        public TaskDialogCallback? Callback;
        public IntPtr CallbackData;
        public uint Width;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    public struct TaskDialogButton
    {
        public int Id;
        public string Text;
    }
}
