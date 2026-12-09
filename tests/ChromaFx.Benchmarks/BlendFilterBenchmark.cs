using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class BlendFilterBenchmark
{
    private Image _image = null!;
    private Blend _blend = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        var overlay = BenchImages.CreateGradient();
        _blend = new Blend(overlay, 0.5f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Blend Filter")]
    [BenchmarkCategory("Filters")]
    public Image BlendChromaFx() => _blend.Apply(_image.Clone(), _region);
}
