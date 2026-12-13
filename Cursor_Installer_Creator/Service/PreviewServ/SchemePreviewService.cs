using System.Globalization;

using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;

using Cursor_Installer_Creator.Data;

using Microsoft.Extensions.Logging;

namespace Cursor_Installer_Creator.Service.PreviewServ;

public sealed class SchemePreviewService(ILogger<SchemePreviewService> logger) : ISchemePreviewService
{
    private const int ImageSize = 64;
    private const int CellWidth = 132;
    private const int CellHeight = 136;
    private const int CellGap = 12;
    private const int CellPadding = 16;
    private const int LabelInset = 8;
    private const int LabelGap = 12;
    private const int MaxColumns = 6;
    private const int PagePadding = 32;
    private const int SubtitleGap = 4;
    private const int HeaderGap = 24;
    private const int MinimumWidth = 480;
    private const double TitleFontSize = 24;
    private const double SubtitleFontSize = 14;
    private const double LabelFontSize = 12;
    private const double CardCornerRadius = 8;

    private static readonly FontFamily PreviewFont = new("fonts:Inter#Inter");
    private static readonly IBrush PageBrush = new ImmutableSolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
    private static readonly IBrush CardBrush = new ImmutableSolidColorBrush(Colors.White);
    private static readonly IPen CardBorder = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(0xE5, 0xE5, 0xE5)), 1);
    private static readonly IBrush TextBrush = new ImmutableSolidColorBrush(Color.FromRgb(0x1B, 0x1B, 0x1B));
    private static readonly IBrush SecondaryTextBrush = new ImmutableSolidColorBrush(Color.FromRgb(0x61, 0x61, 0x61));

    public async Task<byte[]?> CreatePreviewAsync(InfFile infFile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(infFile);

        List<PreviewPointer> pointers = [];
        try
        {
            await LoadPointersAsync(infFile, pointers, cancellationToken);
            if (pointers.Count == 0)
            {
                logger.LogWarning("No pointer of {SchemeName} could be drawn, so the package has no preview", infFile.SchemeName);
                return null;
            }

            return Render(infFile, pointers);
        }
        finally
        {
            foreach (var pointer in pointers)
                pointer.Frame.Dispose();
        }
    }

    private async Task LoadPointersAsync(InfFile infFile, List<PreviewPointer> pointers, CancellationToken cancellationToken)
    {
        foreach (var entry in infFile.Cursors.Where(entry => entry.Cursor is not null).OrderBy(entry => entry.Assignment?.Order ?? int.MaxValue))
        {
            var frames = await entry.Cursor!.GetCursorFramesAsync(ImageSize, cancellationToken);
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

    private byte[] Render(InfFile infFile, IReadOnlyList<PreviewPointer> pointers)
    {
        var title = CreateText(infFile.SchemeName ?? string.Empty, TitleFontSize, FontWeight.SemiBold, TextBrush);
        var subtitle = CreateText(GetSubtitle(infFile), SubtitleFontSize, FontWeight.Normal, SecondaryTextBrush);
        var columns = Math.Min(pointers.Count, MaxColumns);
        var rows = (pointers.Count + columns - 1) / columns;
        var contentWidth = Math.Max(columns * CellWidth + (columns - 1) * CellGap, Math.Max(title.Width, subtitle.Width));
        var width = (int)Math.Ceiling(Math.Max(contentWidth + 2 * PagePadding, MinimumWidth));
        var gridTop = Math.Ceiling(PagePadding + title.Height + SubtitleGap + subtitle.Height + HeaderGap);
        var height = (int)(gridTop + rows * CellHeight + (rows - 1) * CellGap + PagePadding);

        using var target = new RenderTargetBitmap(new PixelSize(width, height));
        using (var context = target.CreateDrawingContext())
        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
        {
            context.DrawRectangle(PageBrush, null, new Rect(0, 0, width, height));
            context.DrawText(title, new Point(PagePadding, PagePadding));
            context.DrawText(subtitle, new Point(PagePadding, PagePadding + title.Height + SubtitleGap));
            for (var index = 0; index < pointers.Count; index++)
            {
                var left = PagePadding + index % columns * (CellWidth + CellGap);
                var top = gridTop + index / columns * (CellHeight + CellGap);
                DrawPointer(context, pointers[index], new Rect(left, top, CellWidth, CellHeight));
            }
        }

        using var output = new MemoryStream();
        target.Save(output, PngBitmapEncoderOptions.Default);
        logger.LogDebug("Drew the preview of {SchemeName}: {Width}x{Height} pixels, {Count} pointers", infFile.SchemeName, width, height, pointers.Count);
        return output.ToArray();
    }

    private static void DrawPointer(DrawingContext context, PreviewPointer pointer, Rect cell)
    {
        context.DrawRectangle(CardBrush, CardBorder, cell.Deflate(0.5), CardCornerRadius, CardCornerRadius);

        var bitmap = pointer.Frame.Frame;
        var size = FitWithin(bitmap.PixelSize, ImageSize);
        var imageLeft = cell.X + Math.Floor((cell.Width - size.Width) / 2);
        var imageTop = cell.Y + CellPadding + Math.Floor((ImageSize - size.Height) / 2);
        context.DrawImage(bitmap, new Rect(bitmap.Size), new Rect(imageLeft, imageTop, size.Width, size.Height));

        var label = CreateText(pointer.Label, LabelFontSize, FontWeight.Normal, TextBrush);
        label.MaxTextWidth = cell.Width - 2 * LabelInset;
        label.MaxLineCount = 2;
        label.Trimming = TextTrimming.CharacterEllipsis;
        label.TextAlignment = TextAlignment.Center;
        context.DrawText(label, new Point(cell.X + LabelInset, cell.Y + CellPadding + ImageSize + LabelGap));
    }

    private static Size FitWithin(PixelSize size, int limit)
    {
        var largestSide = Math.Max(size.Width, size.Height);
        if (largestSide <= limit)
            return new Size(size.Width, size.Height);

        var scale = (double)limit / largestSide;
        return new Size(Math.Round(size.Width * scale), Math.Round(size.Height * scale));
    }

    private static string GetSubtitle(InfFile infFile)
        => string.IsNullOrWhiteSpace(infFile.Artist)
            ? $"Pointers by {infFile.Provider}"
            : $"Pointers by {infFile.Provider} · Artwork by {infFile.Artist.Trim()}";

    private static FormattedText CreateText(string text, double fontSize, FontWeight weight, IBrush brush)
        => new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(PreviewFont, FontStyle.Normal, weight), fontSize, brush);

    private sealed record PreviewPointer(string Label, CursorAnimationFrame Frame);
}
