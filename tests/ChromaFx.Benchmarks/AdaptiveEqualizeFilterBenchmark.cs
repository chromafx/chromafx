using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Normalization;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class AdaptiveEqualizeFilterBenchmark
{
    private Image _image = null!;
    private AdaptiveEqualize _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new AdaptiveEqualize(3);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx AdaptiveEqualize Filter")]
    [BenchmarkCategory("Filters")]
    public Image AdaptiveEqualizeChromaFx() => _filter.Apply(_image.Clone(), _region);
}
