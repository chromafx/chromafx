using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class OilPaintFilterBenchmark
{
    private Image _image = null!;
    private OilPaint _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new OilPaint(3, 20);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx OilPaint Filter")]
    [BenchmarkCategory("Filters")]
    public Image OilPaintChromaFx() => _filter.Apply(_image.Clone(), _region);
}
