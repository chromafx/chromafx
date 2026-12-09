using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.Resampling;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Nearest-neighbor 2000² → 400². Uses CreateFrom / Clone+Mutate — ImageSharp has no
/// non-allocating "resize into new image from immutable source" API; CreateFrom is the
/// Fx peer to that intent (read source, write new). Clone+Apply was unfair to Fx
/// (heap-cloning 16 MB) while IS Clone is pooled.
/// </summary>
[BenchmarkCategory("Compare", "Compare.Resize")]
public class ResizeCompareBenchmark
{
    private const int SourceSize = 2000;
    private const int DestSize = 400;

    private FxImage _fxSource = null!;
    private Resize _fxResize = null!;
    private Image<Rgba32> _sharpSource = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient(SourceSize, SourceSize);
        _fxResize = new Resize(DestSize, DestSize, ResamplingFilter.NearestNeighbor);
        _sharpSource = BenchImages.CreateImageSharpGradient(SourceSize, SourceSize);
    }

    [GlobalCleanup]
    public void Cleanup() => _sharpSource.Dispose();

    [Benchmark(Baseline = true, Description = "ImageSharp Resize NN (clone+Mutate)")]
    public int ImageSharp()
    {
        using var img = _sharpSource.Clone();
        img.Mutate(c => c.Resize(DestSize, DestSize, KnownResamplers.NearestNeighbor));
        return img.Width;
    }

    [Benchmark(Description = "ChromaFx Resize NN CreateFrom")]
    public int ChromaFx()
    {
        var img = _fxResize.CreateFrom(_fxSource);
        return img.Width;
    }
}
