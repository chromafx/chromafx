using BenchmarkDotNet.Attributes;
using ChromaFx.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using FxImage = ChromaFx.Core.Image;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// PNG decode from shared default-compression bytes (encoded once with ImageSharp in setup).
/// </summary>
[BenchmarkCategory("Compare", "Compare.Png")]
public class PngDecodeCompareBenchmark
{
    private byte[] _pngBytes = null!;

    [GlobalSetup]
    public void Setup()
    {
        using var sharp = BenchImages.CreateImageSharpGradient();
        using var stream = new MemoryStream();
        sharp.Save(
            stream,
            new PngEncoder { CompressionLevel = PngCompressionLevel.DefaultCompression }
        );
        _pngBytes = stream.ToArray();

        using var warm = new MemoryStream(_pngBytes);
        _ = FxImage.Load(warm);
    }

    [Benchmark(Baseline = true, Description = "ImageSharp PNG Decode (default)")]
    public int ImageSharp()
    {
        using var stream = new MemoryStream(_pngBytes, writable: false);
        using var img = Image.Load<Rgba32>(stream);
        return img.Width;
    }

    [Benchmark(Description = "ChromaFx PNG Decode (default)")]
    public int ChromaFx()
    {
        using var stream = new MemoryStream(_pngBytes, writable: false);
        var img = FxImage.Load(stream);
        return img.Width;
    }
}
