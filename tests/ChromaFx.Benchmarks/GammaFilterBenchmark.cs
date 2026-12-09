using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Normalization;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class GammaFilterBenchmark
{
    private Image _image = null!;
    private Gamma _gamma = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _gamma = new Gamma(2.2f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Gamma Filter")]
    [BenchmarkCategory("Filters")]
    public Image GammaChromaFx() => _gamma.Apply(_image.Clone(), _region);
}
