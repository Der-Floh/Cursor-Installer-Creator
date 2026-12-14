using System.Globalization;
using System.IO.Compression;

using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Platform;

using Cursor_Installer_Creator.Data;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Service.PreviewServ;

public sealed class SchemePreviewService(ILogger<SchemePreviewService> logger) : ISchemePreviewService
{
    private const int MinimumCellWidth = 132;
    private const int CellGap = 12;
    private const int CellPadding = 16;
    private const int LabelInset = 8;
    private const int LabelGap = 12;
    private const int LabelAreaHeight = 44;
    private const int MaxColumns = 6;
    private const int MaxGridWidth = 1200;
    private const int PagePadding = 32;
    private const int SubtitleGap = 4;
    private const int HeaderGap = 24;
    private const int MinimumWidth = 480;
    private const double TitleFontSize = 24;
    private const double SubtitleFontSize = 14;
    private const double LabelFontSize = 12;
    private const double CardCornerRadius = 8;

    private static readonly FontFamily PreviewFont = new("fonts:Inter#Inter");
    private static readonly PngBitmapEncoderOptions PngOptions = new() { CompressionLevel = CompressionLevel.SmallestSize };
    private static readonly Palette LightPalette = CreatePalette(page: 0xF3F3F3, card: 0xFFFFFF, cardBorder: 0xE5E5E5, text: 0x1B1B1B, secondaryText: 0x616161);
    private static readonly Palette DarkPalette = CreatePalette(page: 0x202020, card: 0x2B2B2B, cardBorder: 0x1D1D1D, text: 0xFFFFFF, secondaryText: 0xCFCFCF);

    public async Task<IReadOnlyList<SchemePreview>> CreatePreviewsAsync(InfFile infFile, int pointerSize, IReadOnlyCollection<PreviewTheme> themes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(infFile);
        ArgumentNullException.ThrowIfNull(themes);
        ArgumentOutOfRangeException.ThrowIfLessThan(pointerSize, Constants.MinimumPreviewPointerSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pointerSize, Constants.MaximumPreviewPointerSize);

        List<PreviewPointer> pointers = [];
        try
        {
            await LoadPointersAsync(infFile, pointerSize, pointers, cancellationToken);
            if (pointers.Count == 0)
            {
                logger.LogWarning("No pointer of {SchemeName} could be drawn, so the package has no preview", infFile.SchemeName);
                return [];
            }

            return [.. themes.Select(theme => new SchemePreview(theme, Render(infFile, pointers, pointerSize, theme)))];
        }
        finally
        {
            foreach (var pointer in pointers)
                pointer.Frame.Dispose();
        }
    }

    private async Task LoadPointersAsync(InfFile infFile, int pointerSize, List<PreviewPointer> pointers, CancellationToken cancellationToken)
    {
        foreach (var entry in infFile.Cursors.Where(entry => entry.Cursor is not null).OrderBy(entry => entry.Assignment?.Order ?? int.MaxValue))
        {
            var frames = await entry.Cursor!.GetCursorFramesAsync(pointerSize, cancellationToken);
            if (frames.Length == 0)
            {
                logger.LogWarning("Leaving {Pointer} out of the preview because its image couldn't be read", entry.Assignment);
                continue;
            }

            pointers.Add(new PreviewPointer(entry.Assignment?.DisplayName ?? entry.Assignment?.Name ?? string.Empty, frames[0]));
            foreach (var unusedFrame in frames.Skip(1))
                unusedFrame.Dispose();
        }
    }

    private byte[] Render(InfFile infFile, IReadOnlyList<PreviewPointer> pointers, int pointerSize, PreviewTheme theme)
    {
        var palette = GetPalette(theme);
        var title = CreateText(infFile.SchemeName ?? string.Empty, TitleFontSize, FontWeight.SemiBold, palette.Text);
        var subtitle = CreateText(GetSubtitle(infFile), SubtitleFontSize, FontWeight.Normal, palette.SecondaryText);
        var cellWidth = Math.Max(MinimumCellWidth, pointerSize + 2 * CellPadding);
        var cellHeight = CellPadding + pointerSize + LabelGap + LabelAreaHeight;
        var columns = Math.Clamp((MaxGridWidth + CellGap) / (cellWidth + CellGap), 1, Math.Min(MaxColumns, pointers.Count));
        var rows = (pointers.Count + columns - 1) / columns;
        var contentWidth = Math.Max(columns * cellWidth + (columns - 1) * CellGap, Math.Max(title.Width, subtitle.Width));
        var width = (int)Math.Ceiling(Math.Max(contentWidth + 2 * PagePadding, MinimumWidth));
        var gridTop = Math.Ceiling(PagePadding + title.Height + SubtitleGap + subtitle.Height + HeaderGap);
        var height = (int)(gridTop + rows * cellHeight + (rows - 1) * CellGap + PagePadding);

        using var target = new RenderTargetBitmap(new PixelSize(width, height));
        using (var context = target.CreateDrawingContext())
        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
        {
            context.DrawRectangle(palette.Page, null, new Rect(0, 0, width, height));
            context.DrawText(title, new Point(PagePadding, PagePadding));
            context.DrawText(subtitle, new Point(PagePadding, PagePadding + title.Height + SubtitleGap));
            for (var index = 0; index < pointers.Count; index++)
            {
                var left = PagePadding + index % columns * (cellWidth + CellGap);
                var top = gridTop + index / columns * (cellHeight + CellGap);
                DrawPointer(context, pointers[index], new Rect(left, top, cellWidth, cellHeight), pointerSize, palette);
            }
        }

        var png = EncodeOpaquePng(target);
        logger.LogDebug("Drew the {Theme} preview of {SchemeName}: {Width}x{Height} pixels, {Count} pointers, {Bytes} bytes", theme, infFile.SchemeName, width, height, pointers.Count, png.Length);
        return png;
    }

    private static void DrawPointer(DrawingContext context, PreviewPointer pointer, Rect cell, int pointerSize, Palette palette)
    {
        context.DrawRectangle(palette.Card, palette.CardBorder, cell.Deflate(0.5), CardCornerRadius, CardCornerRadius);

        var bitmap = pointer.Frame.Frame;
        var size = FitWithin(bitmap.PixelSize, pointerSize);
        var imageLeft = cell.X + Math.Floor((cell.Width - size.Width) / 2);
        var imageTop = cell.Y + CellPadding + Math.Floor((pointerSize - size.Height) / 2);
        context.DrawImage(bitmap, new Rect(bitmap.Size), new Rect(imageLeft, imageTop, size.Width, size.Height));

        var label = CreateText(pointer.Label, LabelFontSize, FontWeight.Normal, palette.Text);
        label.MaxTextWidth = cell.Width - 2 * LabelInset;
        label.MaxLineCount = 2;
        label.Trimming = TextTrimming.CharacterEllipsis;
        label.TextAlignment = TextAlignment.Center;
        context.DrawText(label, new Point(cell.X + LabelInset, cell.Y + CellPadding + pointerSize + LabelGap));
    }

    private static byte[] EncodeOpaquePng(RenderTargetBitmap image)
    {
        using var opaque = new WriteableBitmap(image.PixelSize, image.Dpi, PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var framebuffer = opaque.Lock())
            image.CopyPixels(framebuffer);

        using var output = new MemoryStream();
        opaque.Save(output, PngOptions);
        return output.ToArray();
    }

    private static Size FitWithin(PixelSize size, int limit)
    {
        var largestSide = Math.Max(size.Width, size.Height);
        if (largestSide <= limit)
            return new Size(size.Width, size.Height);

        var scale = (double)limit / largestSide;
        return new Size(Math.Round(size.Width * scale), Math.Round(size.Height * scale));
    }

    private static Palette GetPalette(PreviewTheme theme) => theme switch
    {
        PreviewTheme.Light => LightPalette,
        PreviewTheme.Dark => DarkPalette,
        _ => throw new NotSupportedException($"Unsupported preview theme: {theme}"),
    };

    private static Palette CreatePalette(uint page, uint card, uint cardBorder, uint text, uint secondaryText)
        => new(Brush(page), Brush(card), new ImmutablePen(Brush(cardBorder), 1), Brush(text), Brush(secondaryText));

    private static ImmutableSolidColorBrush Brush(uint rgb) => new(Color.FromUInt32(0xFF000000 | rgb));

    private static string GetSubtitle(InfFile infFile)
        => string.IsNullOrWhiteSpace(infFile.Artist)
            ? $"Pointers by {infFile.Provider}"
            : $"Pointers by {infFile.Provider} · Artwork by {infFile.Artist.Trim()}";

    private static FormattedText CreateText(string text, double fontSize, FontWeight weight, IBrush brush)
        => new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(PreviewFont, FontStyle.Normal, weight), fontSize, brush);

    private sealed record PreviewPointer(string Label, CursorAnimationFrame Frame);

    private sealed record Palette(IBrush Page, IBrush Card, IPen CardBorder, IBrush Text, IBrush SecondaryText);
}
