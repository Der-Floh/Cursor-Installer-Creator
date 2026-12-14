using System.Diagnostics;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Cursor_Installer_Creator.Data;
using Cursor_Installer_Creator.Service.NotificationServ;

using Microsoft.Extensions.DependencyInjection;

namespace Cursor_Installer_Creator.Views;

public sealed partial class BitmapAnimation : UserControl
{
    public static readonly StyledProperty<ICursor?> ICursorProperty =
        AvaloniaProperty.Register<BitmapAnimation, ICursor?>(nameof(ICursor));

    public ICursor? ICursor
    {
        get => GetValue(ICursorProperty);
        set => SetValue(ICursorProperty, value);
    }

    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();
    private TimeSpan _nextFrameAt;
    private CursorAnimationFrame[] _frames = [];
    private CursorAnimationFrame? _shownFrame;
    private int _frameIndex;
    private CancellationTokenSource? _loadCts;
    private int _loadGeneration;
    private ICursor? _loadedForCursor;
    private int _loadedForPixels;
    private ScreenSize _screenSize;
    private readonly TranslateTransform _imageTransform = new();

    public BitmapAnimation()
    {
        InitializeComponent();

        AnimationImage.RenderTransform = _imageTransform;
        LayoutUpdated += OnLayoutUpdated;

        _timer = new DispatcherTimer();
        _timer.Tick += Timer_Tick;
    }

    public bool ApplyHotspotOffset { get; set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ICursorProperty && this.IsAttachedToVisualTree())
            StartReload();

        if (change.Property == WidthProperty && this.IsAttachedToVisualTree() && ICursor is not null)
            StartReload();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        StartReload();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        StopAnimation();
        CancelLoad();
        _loadGeneration++;
        _loadedForPixels = 0;
        // Keep _frames alive - if the same ICursor is reattached we can skip re-decoding.
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        var screenSize = MeasureScreenSize();
        if (screenSize.Pixels != _screenSize.Pixels && ICursor is not null)
        {
            StartReload();
            return;
        }

        _screenSize = screenSize;
        PlaceImage();
    }

    private async void StartReload()
    {
        try
        {
            await ReloadAsync();
        }
        catch (OperationCanceledException) { /* superseded by a newer load */ }
        catch (Exception ex)
        {
            App.Services.GetService<INotificationService>()?.ShowError(ex.Message);
        }
    }

    public async Task ReloadAsync()
    {
        var cursor = ICursor;
        _screenSize = MeasureScreenSize();
        var screenPixels = _screenSize.Pixels;

        if (cursor is not null && cursor == _loadedForCursor && screenPixels == _loadedForPixels && _frames.Length > 0)
        {
            StopAnimation();
            _frameIndex = 0;
            RestartAnimation();
            return;
        }

        StopAnimation();
        CancelLoad();
        var generation = ++_loadGeneration;

        if (cursor is null)
        {
            DisposeFrames();
            return;
        }

        var cts = new CancellationTokenSource();
        _loadCts = cts;

        CursorAnimationFrame[] decoded;
        try
        {
            decoded = await cursor.GetScreenFramesAsync(screenPixels, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        var usable = decoded.Where(x => x is not null && x.Frame is not null).ToArray();

        // A newer reload has taken over: dispose only what this call decoded and
        // leave all shared state (frames, image source, CTS) to the winner.
        if (generation != _loadGeneration)
        {
            DisposeAll(usable);
            return;
        }

        // The previously displayed frames stay alive until the new ones are on screen.
        var previous = _frames;
        _frames = usable;
        _loadedForCursor = cursor;
        _loadedForPixels = screenPixels;
        _frameIndex = 0;

        if (usable.Length == 0)
            ShowFrame(null);
        else if (cursor.Type != CursorType.ani)
            ShowFrame(usable[0]); // Non-ANI cursors are treated as static images.
        else
            RestartAnimation();

        DisposeAll(previous);
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_frames.Length == 0)
            return;

        var elapsed = _stopwatch.Elapsed;

        // Advance at least one frame; skip additional frames if the UI thread was busy
        do
        {
            _frameIndex = (_frameIndex + 1) % _frames.Length;
            _nextFrameAt += GetFrameDuration(_frameIndex);
        }
        while (_nextFrameAt <= elapsed);

        ShowFrame(_frames[_frameIndex]);
        ScheduleNextFrame();
    }

    private void ShowFrame(CursorAnimationFrame? frame)
    {
        _shownFrame = frame;
        PlaceImage();
        AnimationImage.Source = frame?.Frame;
    }

    private void PlaceImage()
    {
        if (_shownFrame is not { } frame || _screenSize.Pixels <= 0)
        {
            AnimationImage.Width = double.NaN;
            AnimationImage.Height = double.NaN;
            _imageTransform.X = 0;
            _imageTransform.Y = 0;
            return;
        }

        var pixelSize = frame.Frame.PixelSize;
        var imagePixels = Math.Max(pixelSize.Width, pixelSize.Height);
        var drawnPixels = CursorImageScaling.GetDrawnSize(imagePixels, _screenSize.Pixels);
        var unitsPerImagePixel = (double)drawnPixels / imagePixels / _screenSize.Scale;
        var imageSize = new Size(pixelSize.Width * unitsPerImagePixel, pixelSize.Height * unitsPerImagePixel);

        AnimationImage.Width = imageSize.Width;
        AnimationImage.Height = imageSize.Height;
        RenderOptions.SetBitmapInterpolationMode(AnimationImage, imagePixels > _screenSize.Pixels ? BitmapInterpolationMode.HighQuality : BitmapInterpolationMode.None);

        var offset = ApplyHotspotOffset
            ? new Vector(-frame.HotspotX * unitsPerImagePixel, -frame.HotspotY * unitsPerImagePixel)
            : SnapToScreenPixels(new Vector((Width - imageSize.Width) / 2, (GetBoxHeight() - imageSize.Height) / 2));
        _imageTransform.X = offset.X;
        _imageTransform.Y = offset.Y;
    }

    private Vector SnapToScreenPixels(Vector offset)
    {
        if (TopLevel.GetTopLevel(this) is not { } topLevel || this.TranslatePoint(default, topLevel) is not { } origin)
            return offset;

        var x = origin.X * topLevel.RenderScaling + offset.X * _screenSize.Scale;
        var y = origin.Y * topLevel.RenderScaling + offset.Y * _screenSize.Scale;
        return new Vector(offset.X + (Math.Round(x) - x) / _screenSize.Scale, offset.Y + (Math.Round(y) - y) / _screenSize.Scale);
    }

    private ScreenSize MeasureScreenSize()
    {
        if (double.IsNaN(Width) || Width <= 0 || TopLevel.GetTopLevel(this) is not { } topLevel)
            return default;

        var scale = this.GetVisualAncestors()
            .OfType<LayoutTransformControl>()
            .Aggregate(topLevel.RenderScaling, (total, host) => total * (host.LayoutTransform?.Value.M11 ?? 1));
        return new ScreenSize((int)Math.Round(Width * scale), scale);
    }

    private double GetBoxHeight() => double.IsNaN(Height) ? Width : Height;

    private void RestartAnimation()
    {
        ShowFrame(_frames.Length > 0 ? _frames[0] : null);

        if (_frames.Length > 1)
        {
            _stopwatch.Restart();
            _nextFrameAt = GetFrameDuration(0);
            ScheduleNextFrame();
        }
    }

    private void ScheduleNextFrame()
    {
        if (_frames.Length == 0)
            return;

        var remaining = _nextFrameAt - _stopwatch.Elapsed;
        if (remaining < TimeSpan.FromMilliseconds(1))
            remaining = TimeSpan.FromMilliseconds(1);

        _timer.Stop();
        _timer.Interval = remaining;
        _timer.Start();
    }

    private TimeSpan GetFrameDuration(int index)
    {
        var d = _frames[index].Duration;
        return d > TimeSpan.Zero ? d : TimeSpan.FromMilliseconds(100);
    }

    private void StopAnimation()
    {
        _timer.Stop();
        _stopwatch.Stop();
    }

    private void CancelLoad()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;
    }

    private void DisposeFrames()
    {
        var frames = _frames;
        _frames = [];
        _loadedForCursor = null;
        _frameIndex = 0;

        ShowFrame(null);
        DisposeAll(frames);
    }

    private static void DisposeAll(IEnumerable<CursorAnimationFrame> frames)
    {
        foreach (var frame in frames)
        {
            frame.Dispose();
        }
    }

    private readonly record struct ScreenSize(int Pixels, double Scale);
}
