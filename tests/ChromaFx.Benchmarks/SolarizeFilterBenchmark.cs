using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class SolarizeFilterBenchmark
{
    private Image _image = null!;
    private Solarize _solarize = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _solarize = new Solarize(0.5f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Solarize Filter")]
    [BenchmarkCategory("Filters")]
    public Image SolarizeChromaFx() => _solarize.Apply(_image.Clone(), _region);
}
