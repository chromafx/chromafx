using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Filters.Binary;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class AdaptiveThresholdBenchmark
{
    private Image _image = null!;
    private AdaptiveThreshold _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new AdaptiveThreshold(3, Color.Black, Color.White, 0.5f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx AdaptiveThreshold Filter")]
    [BenchmarkCategory("Filters")]
    public Image AdaptiveThresholdChromaFx() => _filter.Apply(_image.Clone(), _region);
}
