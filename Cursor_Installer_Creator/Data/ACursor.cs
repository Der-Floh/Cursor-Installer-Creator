using Ani.Reader;
using Ani.Reader.Models;

using Avalonia.Media.Imaging;

namespace Cursor_Installer_Creator.Data;

public sealed class ACursor : CursorBase
{
    public ACursor(byte[] cursorBytes, CursorType type, CursorAssignment? assignment = null, string? fileName = null) : base(cursorBytes, type, assignment, fileName) { }

    public override Task<CursorAnimationFrame[]> GetCursorFramesAsync(int targetSize = 0, CancellationToken cancellationToken = default)
        => DecodeFramesAsync(aniData => SelectBestAnimationIndex(aniData, targetSize), cancellationToken);

    public override Task<CursorAnimationFrame[]> GetScreenFramesAsync(int screenPixels, CancellationToken cancellationToken = default)
        => DecodeFramesAsync(aniData => SelectScreenAnimationIndex(aniData, screenPixels), cancellationToken);

    public override async Task<int> GetLargestImageSizeAsync(CancellationToken cancellationToken = default)
    {
        var aniReader = new AniReader();
        var aniDatas = await Task.Run(() => aniReader.Read(CursorBytes), cancellationToken);
        var aniData = aniDatas?.FirstOrDefault();
        return aniData?.Animations.Select(animation => Math.Max(animation.Width, animation.Height)).DefaultIfEmpty().Max() ?? 0;
    }

    private async Task<CursorAnimationFrame[]> DecodeFramesAsync(Func<AniData, int> selectAnimationIndex, CancellationToken cancellationToken)
    {
        var frames = new List<CursorAnimationFrame>();
        var aniReader = new AniReader();
        var aniDatas = await Task.Run(() => aniReader.Read(CursorBytes), cancellationToken);
        if (aniDatas is null)
            return [];

        var aniData = aniDatas.FirstOrDefault();
        if (aniData is null)
            return [];

        var index = selectAnimationIndex(aniData);

        var hotspots = aniData.Animations[index].FrameHotspots.ToArray();
        var allHotspotXSame = hotspots.All(item => item.HotspotX == hotspots[0].HotspotX);
        var allHotspotYSame = hotspots.All(item => item.HotspotY == hotspots[0].HotspotY);
        var hasGlobalHotspot = allHotspotXSame && allHotspotYSame;
        ushort? globalHotspotX = hasGlobalHotspot ? hotspots[0].HotspotX : null;
        ushort? globalHotspotY = hasGlobalHotspot ? hotspots[0].HotspotY : null;

        try
        {
            foreach (var frame in aniData.Frames)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var bytes = await aniData.GetFrameBytes(aniData.Animations[index], frame);
                if (bytes is null)
                    continue;

                var hotspotX = globalHotspotX ?? 0;
                var hotspotY = globalHotspotY ?? 0;
                if (!hasGlobalHotspot)
                {
                    var hotspot = hotspots.FirstOrDefault(x => x.FramePosition == frame.Position);
                    hotspotX = hotspot?.HotspotX ?? 0;
                    hotspotY = hotspot?.HotspotY ?? 0;
                }

                var stream = new MemoryStream(bytes);
                var bitmap = new Bitmap(stream);
                frames.Add(new CursorAnimationFrame(frame.Duration, bitmap, hotspotX, hotspotY));
            }
        }
        catch (OperationCanceledException)
        {
            foreach (var decoded in frames)
            {
                decoded.Dispose();
            }
            throw;
        }

        return [.. frames];
    }

    private static int SelectBestAnimationIndex(AniData aniData, int targetSize)
    {
        if (targetSize <= 0)
            return aniData.PreferredAnimationIndex();

        var candidates = aniData.Animations
            .Select((a, i) => (a, i))
            .Where(x => x.a.Width >= targetSize && x.a.Height >= targetSize)
            .ToArray();

        if (candidates.Length == 0)
            return aniData.PreferredAnimationIndex();

        return candidates
            .OrderBy(x => x.a.Width * x.a.Height)
            .ThenByDescending(x => x.a.BitCount)
            .First().i;
    }

    private static int SelectScreenAnimationIndex(AniData aniData, int screenPixels)
    {
        if (screenPixels <= 0)
            return aniData.PreferredAnimationIndex();

        var animations = aniData.Animations
            .Select((animation, index) => (Size: Math.Max(animation.Width, animation.Height), animation.BitCount, Index: index))
            .ToArray();
        var size = CursorImageScaling.PickImageSize(animations.Select(animation => animation.Size), screenPixels);
        return size is null
            ? aniData.PreferredAnimationIndex()
            : animations.Where(animation => animation.Size == size).MaxBy(animation => animation.BitCount).Index;
    }
}
