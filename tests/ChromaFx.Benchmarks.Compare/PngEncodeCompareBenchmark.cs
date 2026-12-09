using BenchmarkDotNet.Attributes;
using ChromaFx.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using FxImage = ChromaFx.Core.Image;
using FxPngEncoder = ChromaFx.IO.Encoders.PngEncoder;
using SharpPngEncoder = SixLabors.ImageSharp.Formats.Png.PngEncoder;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// PNG encode from a matching 512² opaque gradient. Both use library defaults
/// (Fx has no compression-level knob yet; IS defaults to DefaultCompression).
/// </summary>
[BenchmarkCategory("Compare", "Compare.Png")]
public class PngEncodeCompareBenchmark
{
    private FxImage _fxImage = null!;
    private Image<Rgba32> _sharpImage = null!;
    private FxPngEncoder _fxEncoder = null!;
    private SharpPngEncoder _sharpEncoder = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxImage = BenchImages.CreateChromaFxGradient();
        _fxEncoder = new FxPngEncoder();
        _sharpImage = BenchImages.CreateImageSharpGradient();
        _sharpEncoder = new SharpPngEncoder
        {
            CompressionLevel = PngCompressionLevel.DefaultCompression,
        };
    }

    [GlobalCleanup]
    public void Cleanup() => _sharpImage.Dispose();

    [Benchmark(Baseline = true, Description = "ImageSharp PNG Encode (default)")]
    public long ImageSharp()
    {
        using var stream = new MemoryStream();
        _sharpImage.Save(stream, _sharpEncoder);
        return stream.Length;
    }

    [Benchmark(Description = "ChromaFx PNG Encode (default)")]
    public long ChromaFx()
    {
        using var stream = new MemoryStream();
        _fxImage.Save(stream, _fxEncoder);
        return stream.Length;
    }
}
