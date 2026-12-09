using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class PosterizeFilterBenchmark
{
    private Image _image = null!;
    private Posterize _posterize = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _posterize = new Posterize(4);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Posterize Filter")]
    [BenchmarkCategory("Filters")]
    public Image PosterizeChromaFx() => _posterize.Apply(_image.Clone(), _region);
}
