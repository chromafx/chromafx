using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.Resampling;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Lanczos3 resize 512² → 256². Fx CreateFrom vs ImageSharp clone+Mutate.
/// </summary>
[BenchmarkCategory("Compare", "Compare.Resize")]
public class ResizeLanczos3CompareBenchmark
{
    private const int SourceSize = 512;
    private const int DestSize = 256;

    private FxImage _fxSource = null!;
    private Resize _fxResize = null!;
    private Image<Rgba32> _sharpSource = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient(SourceSize, SourceSize);
        _fxResize = new Resize(DestSize, DestSize, ResamplingFilter.Lanczos3);
        _sharpSource = BenchImages.CreateImageSharpGradient(SourceSize, SourceSize);
    }

    [GlobalCleanup]
    public void Cleanup() => _sharpSource.Dispose();

    [Benchmark(Baseline = true, Description = "ImageSharp Resize Lanczos3")]
    public int ImageSharp()
    {
        using var img = _sharpSource.Clone();
        img.Mutate(c => c.Resize(DestSize, DestSize, KnownResamplers.Lanczos3));
        return img.Width;
    }

    [Benchmark(Description = "ChromaFx Resize Lanczos3 CreateFrom")]
    public int ChromaFx()
    {
        var img = _fxResize.CreateFrom(_fxSource);
        return img.Width;
    }
}
