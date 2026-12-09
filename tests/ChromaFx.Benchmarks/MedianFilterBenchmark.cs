using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Smoothing;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class MedianFilterBenchmark
{
    private Image _image = null!;
    private Median _median = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _median = new Median(3);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Median Filter")]
    [BenchmarkCategory("Filters")]
    public Image MedianChromaFx() => _median.Apply(_image.Clone(), _region);
}
