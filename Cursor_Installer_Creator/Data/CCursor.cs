using Avalonia.Media.Imaging;

using Ico.Reader;
using Ico.Reader.Data;

namespace Cursor_Installer_Creator.Data;

public sealed class CCursor : CursorBase
{
    public CCursor(byte[] cursorBytes, CursorType type, CursorAssignment? assignment = null, string? fileName = null) : base(cursorBytes, type, assignment, fileName) { }

    public override Task<CursorAnimationFrame[]> GetCursorFramesAsync(int targetSize = 0, CancellationToken cancellationToken = default)
        => DecodeImageAsync(icoData => SelectBestImageIndex(icoData, targetSize), cancellationToken);

    public override Task<CursorAnimationFrame[]> GetScreenFramesAsync(int screenPixels, CancellationToken cancellationToken = default)
        => DecodeImageAsync(icoData => SelectScreenImageIndex(icoData, screenPixels), cancellationToken);

    public override async Task<int> GetLargestImageSizeAsync(CancellationToken cancellationToken = default)
    {
        var icoReader = new IcoReader();
        var icoData = await Task.Run(() => icoReader.Read(CursorBytes), cancellationToken);
        return icoData?.ImageReferences.Select(image => Math.Max(image.Width, image.Height)).DefaultIfEmpty().Max() ?? 0;
    }

    private async Task<CursorAnimationFrame[]> DecodeImageAsync(Func<IcoData, int> selectImageIndex, CancellationToken cancellationToken)
    {
        var icoReader = new IcoReader();
        var icoData = await Task.Run(() => icoReader.Read(CursorBytes), cancellationToken);
        if (icoData is null)
            return [];

        var index = selectImageIndex(icoData);
        var bytes = await icoData.GetImageAsync(index);
        if (bytes is null)
            return [];

        cancellationToken.ThrowIfCancellationRequested();

        var stream = new MemoryStream(bytes);
        var bitmap = new Bitmap(stream);

        var imageRef = icoData.ImageReferences[index];
        var hotspotX = imageRef.HotspotX;
        var hotspotY = imageRef.HotspotY;

        return [new CursorAnimationFrame(TimeSpan.Zero, bitmap, hotspotX, hotspotY)];
    }

    private static int SelectBestImageIndex(IcoData icoData, int targetSize)
    {
        if (targetSize <= 0)
            return icoData.PreferredImageIndex();

        var refs = icoData.ImageReferences;
        var candidates = refs
            .Select((r, i) => (r, i))
            .Where(x => x.r.Width >= targetSize && x.r.Height >= targetSize)
            .ToArray();

        if (candidates.Length == 0)
            return icoData.PreferredImageIndex();

        return candidates
            .OrderBy(x => x.r.Width * x.r.Height)
            .ThenByDescending(x => x.r.BitCount)
            .First().i;
    }

    private static int SelectScreenImageIndex(IcoData icoData, int screenPixels)
    {
        if (screenPixels <= 0)
            return icoData.PreferredImageIndex();

        var images = icoData.ImageReferences
            .Select((image, index) => (Size: Math.Max(image.Width, image.Height), image.BitCount, Index: index))
            .ToArray();
        var size = CursorImageScaling.PickImageSize(images.Select(image => image.Size), screenPixels);
        return size is null
            ? icoData.PreferredImageIndex()
            : images.Where(image => image.Size == size).MaxBy(image => image.BitCount).Index;
    }
}
