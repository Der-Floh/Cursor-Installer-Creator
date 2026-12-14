namespace Cursor_Installer_Creator.Data;

public static class CursorImageScaling
{
    public const double MaxShrinkFactor = 2;
    public const double MinSmallerImageFill = 0.75;

    /// <summary>
    /// Picks the image size to draw in a square of <paramref name="screenPixels"/>: the exact size, else the next larger
    /// size if it shrinks by at most <see cref="MaxShrinkFactor"/>, else the next smaller size if it fills at least
    /// <see cref="MinSmallerImageFill"/> of the square, else whichever of the two exists. Returns null without sizes.
    /// </summary>
    public static int? PickImageSize(IEnumerable<int> imageSizes, int screenPixels)
    {
        ArgumentNullException.ThrowIfNull(imageSizes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(screenPixels);

        var sizes = imageSizes.Where(size => size > 0).ToHashSet();
        if (sizes.Contains(screenPixels))
            return screenPixels;

        var larger = sizes.Where(size => size > screenPixels).Min(size => (int?)size);
        var smaller = sizes.Where(size => size < screenPixels).Max(size => (int?)size);

        if (larger is { } largerSize && largerSize <= screenPixels * MaxShrinkFactor)
            return largerSize;
        if (smaller is { } smallerSize && GetDrawnSize(smallerSize, screenPixels) >= screenPixels * MinSmallerImageFill)
            return smallerSize;
        return larger ?? smaller;
    }

    /// <summary>
    /// Gets the size an image is drawn at in a square of <paramref name="screenPixels"/>: shrunk to the square when it is
    /// larger, otherwise enlarged by the largest whole-number factor that still fits.
    /// </summary>
    public static int GetDrawnSize(int imageSize, int screenPixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(imageSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(screenPixels);

        return imageSize >= screenPixels ? screenPixels : imageSize * (screenPixels / imageSize);
    }
}
