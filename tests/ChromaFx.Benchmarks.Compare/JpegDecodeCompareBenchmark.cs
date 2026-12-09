using BenchmarkDotNet.Attributes;
using ChromaFx.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using FxImage = ChromaFx.Core.Image;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// JPEG decode from shared Q90 4:2:0 bytes (encoded once with ImageSharp in setup).
/// </summary>
[BenchmarkCategory("Compare", "Compare.Jpeg")]
public class JpegDecodeCompareBenchmark
{
    private byte[] _jpegBytes = null!;

    [GlobalSetup]
    public void Setup()
    {
        using var sharp = BenchImages.CreateImageSharpGradient();
        using var stream = new MemoryStream();
        sharp.Save(
            stream,
            new JpegEncoder { Quality = 90, ColorType = JpegColorType.YCbCrRatio420 }
        );
        _jpegBytes = stream.ToArray();

        // Touch Fx codec registration / warm path outside the timed loop.
        using var warm = new MemoryStream(_jpegBytes);
        _ = FxImage.Load(warm);
    }

    [Benchmark(Baseline = true, Description = "ImageSharp JPEG Decode Q90 4:2:0")]
    public int ImageSharp()
    {
        using var stream = new MemoryStream(_jpegBytes, writable: false);
        using var img = Image.Load<Rgba32>(stream);
        return img.Width;
    }

    [Benchmark(Description = "ChromaFx JPEG Decode Q90 4:2:0")]
    public int ChromaFx()
    {
        using var stream = new MemoryStream(_jpegBytes, writable: false);
        var img = FxImage.Load(stream);
        return img.Width;
    }
}
