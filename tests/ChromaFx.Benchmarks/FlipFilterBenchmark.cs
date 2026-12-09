using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class FlipFilterBenchmark
{
    private Image _image = null!;
    private Flip _flip = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _flip = new Flip(FlipDirection.Horizontal | FlipDirection.Vertical);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Flip")]
    [BenchmarkCategory("Filters")]
    public Image FlipChromaFx() => _flip.Apply(_image.Clone(), _region);
}
