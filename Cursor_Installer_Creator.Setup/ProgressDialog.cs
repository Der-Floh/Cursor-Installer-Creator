using System.Diagnostics;
using System.Runtime.InteropServices;

using Cursor_Installer_Creator.Setup.Interop;

namespace Cursor_Installer_Creator.Setup;

internal sealed class ProgressDialog
{
    private const long MinimumVisibleMilliseconds = 1000;
    private const int MarqueeIntervalMilliseconds = 30;

    private readonly string _title;
    private readonly string _instruction;
    private readonly string _content;
    private readonly IntPtr _icon;
    private readonly Action _work;
    private readonly ComCtl32.TaskDialogCallback _callback;
    private readonly Stopwatch _visibleTime = new();
    private Exception? _failure;
    private volatile bool _finished;

    public ProgressDialog(string title, string instruction, string content, IntPtr icon, Action work)
    {
        _title = title ?? throw new ArgumentNullException(nameof(title));
        _instruction = instruction ?? throw new ArgumentNullException(nameof(instruction));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _icon = icon;
        _work = work ?? throw new ArgumentNullException(nameof(work));
        _callback = OnNotification;
    }

    public Exception? Show()
    {
        var config = new ComCtl32.TaskDialogConfig
        {
            Size = ComCtl32.TaskDialogConfigSize,
            Flags = ComCtl32.TdfShowMarqueeProgressBar | ComCtl32.TdfCallbackTimer,
            CommonButtons = ComCtl32.TdcbfCancelButton,
            WindowTitle = _title,
            MainInstruction = _instruction,
            Content = _content,
            Callback = _callback,
        };
        SchemeIcon.ApplyTo(ref config, _icon);

        Marshal.ThrowExceptionForHR(ComCtl32.TaskDialogIndirect(ref config, out _, out _, IntPtr.Zero));
        return _failure;
    }

    private int OnNotification(IntPtr window, uint notification, IntPtr wParam, IntPtr lParam, IntPtr referenceData)
    {
        switch (notification)
        {
            case ComCtl32.TdnCreated:
                SchemeIcon.ShowOnWindow(window, _icon);
                StartWork(window);
                break;
            case ComCtl32.TdnTimer when _finished && _visibleTime.ElapsedMilliseconds >= MinimumVisibleMilliseconds:
                Close(window);
                break;
            case ComCtl32.TdnButtonClicked when !_finished:
                return ComCtl32.SFalse;
        }

        return ComCtl32.SOk;
    }

    private void StartWork(IntPtr window)
    {
        User32.SendMessage(window, ComCtl32.TdmSetProgressBarMarquee, (IntPtr)1, (IntPtr)MarqueeIntervalMilliseconds);
        DisableClosing(window);
        _visibleTime.Start();
        new Thread(RunWork) { IsBackground = true }.Start();
    }

    private static void DisableClosing(IntPtr window)
    {
        User32.SendMessage(window, ComCtl32.TdmEnableButton, (IntPtr)ComCtl32.IdCancel, IntPtr.Zero);
        User32.EnableMenuItem(User32.GetSystemMenu(window, false), User32.ScClose, User32.MfByCommand | User32.MfGrayed);
    }

    private static void Close(IntPtr window)
    {
        User32.SendMessage(window, ComCtl32.TdmEnableButton, (IntPtr)ComCtl32.IdCancel, (IntPtr)1);
        User32.SendMessage(window, ComCtl32.TdmClickButton, (IntPtr)ComCtl32.IdCancel, IntPtr.Zero);
    }

    private void RunWork()
    {
        try
        {
            _work();
        }
        catch (Exception ex)
        {
            _failure = ex;
        }
        finally
        {
            _finished = true;
        }
    }
}
