using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.ColorMatrix;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class ContrastFilterBenchmark
{
    private Image _image = null!;
    private Contrast _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new Contrast(1.2f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Contrast Filter")]
    [BenchmarkCategory("Filters")]
    public Image ContrastChromaFx() => _filter.Apply(_image.Clone(), _region);
}
