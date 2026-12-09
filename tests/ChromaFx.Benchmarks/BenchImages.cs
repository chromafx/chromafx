using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

/// <summary>
/// Shared test images for filter/codec smoke benches.
/// </summary>
internal static class BenchImages
{
    public const int DefaultSize = 512;

    /// <summary>
    /// Creates a filled XY gradient so content-sensitive filters see real variation.
    /// </summary>
    public static Image CreateGradient(int width = DefaultSize, int height = DefaultSize)
    {
        var image = new Image(width, height);
        for (var y = 0; y < height; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 0; x < width; x++)
                row[x] = new Color((byte)(x & 255), (byte)(y & 255), (byte)((x + y) & 255), 255);
        }

        return image;
    }

    /// <summary>
    /// Creates a solid-color image (e.g. FloodFill fills the whole frame).
    /// </summary>
    public static Image CreateSolid(
        Color color,
        int width = DefaultSize,
        int height = DefaultSize
    )
    {
        var image = new Image(width, height);
        image.Fill(color);
        return image;
    }

    public static Rectangle FullRegion(Image image) => new(0, 0, image.Width, image.Height);
}
