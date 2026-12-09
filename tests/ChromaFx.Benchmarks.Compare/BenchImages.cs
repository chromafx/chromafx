using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using FxColor = ChromaFx.Core.Colors.Color;
using FxImage = ChromaFx.Core.Image;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Matching gradient sources for ChromaFx and ImageSharp (built independently in setup).
/// </summary>
internal static class BenchImages
{
    public const int DefaultSize = 512;

    public static FxImage CreateChromaFxGradient(
        int width = DefaultSize,
        int height = DefaultSize
    )
    {
        var image = new FxImage(width, height);
        for (var y = 0; y < height; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 0; x < width; x++)
                row[x] = new FxColor((byte)(x & 255), (byte)(y & 255), (byte)((x + y) & 255), 255);
        }

        return image;
    }

    public static Image<Rgba32> CreateImageSharpGradient(
        int width = DefaultSize,
        int height = DefaultSize
    )
    {
        var image = new Image<Rgba32>(width, height);
        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < width; x++)
                    row[x] = new Rgba32(
                        (byte)(x & 255),
                        (byte)(y & 255),
                        (byte)((x + y) & 255),
                        255
                    );
            }
        });
        return image;
    }
}
