using BenchmarkDotNet.Attributes;
using ChromaFx.IO;
using ChromaFx.IO.Encoders;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using FxImage = ChromaFx.Core.Image;
using FxJpegEncoder = ChromaFx.IO.Encoders.JpegEncoder;
using SharpJpegEncoder = SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// JPEG encode at quality 90, explicit 4:2:0 chroma, from a matching 512² opaque gradient.
/// ImageSharp is the baseline.
/// </summary>
[BenchmarkCategory("Compare", "Compare.Jpeg")]
public class JpegEncodeCompareBenchmark
{
    private FxImage _fxImage = null!;
    private Image<Rgba32> _sharpImage = null!;
    private FxJpegEncoder _fxEncoder = null!;
    private SharpJpegEncoder _sharpEncoder = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxImage = BenchImages.CreateChromaFxGradient();
        _fxEncoder = new FxJpegEncoder
        {
            Quality = 90,
            Subsample = JpegChromaSubsample.Ratio420,
        };
        _sharpImage = BenchImages.CreateImageSharpGradient();
        _sharpEncoder = new SharpJpegEncoder
        {
            Quality = 90,
            ColorType = JpegColorType.YCbCrRatio420,
        };
    }

    [GlobalCleanup]
    public void Cleanup() => _sharpImage.Dispose();

    [Benchmark(Baseline = true, Description = "ImageSharp JPEG Encode Q90 4:2:0")]
    public long ImageSharp()
    {
        using var stream = new MemoryStream();
        _sharpImage.Save(stream, _sharpEncoder);
        return stream.Length;
    }

    [Benchmark(Description = "ChromaFx JPEG Encode Q90 4:2:0")]
    public long ChromaFx()
    {
        using var stream = new MemoryStream();
        _fxImage.Save(stream, _fxEncoder);
        return stream.Length;
    }
}
