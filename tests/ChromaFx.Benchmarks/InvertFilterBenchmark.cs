using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class InvertFilterBenchmark
{
    private Image _image = null!;
    private Invert _invert = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _invert = new Invert();
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Invert Filter")]
    [BenchmarkCategory("Filters")]
    public Image InvertChromaFx() => _invert.Apply(_image.Clone(), _region);
}
