using System.Runtime.InteropServices;

namespace Cursor_Installer_Creator.Setup.Interop;

internal sealed class TaskDialogButtons : IDisposable
{
    private static readonly int ButtonSize = Marshal.SizeOf(typeof(ComCtl32.TaskDialogButton));

    private readonly int _count;

    public TaskDialogButtons(IReadOnlyList<ComCtl32.TaskDialogButton> buttons)
    {
        if (buttons is null)
            throw new ArgumentNullException(nameof(buttons));

        _count = buttons.Count;
        Pointer = Marshal.AllocHGlobal(ButtonSize * _count);
        for (var i = 0; i < _count; i++)
            Marshal.StructureToPtr(buttons[i], ElementAt(i), fDeleteOld: false);
    }

    public IntPtr Pointer { get; }

    public uint Count => (uint)_count;

    public void Dispose()
    {
        for (var i = 0; i < _count; i++)
            Marshal.DestroyStructure(ElementAt(i), typeof(ComCtl32.TaskDialogButton));
        Marshal.FreeHGlobal(Pointer);
    }

    private IntPtr ElementAt(int index) => Pointer + index * ButtonSize;
}
