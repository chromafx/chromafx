using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class RotateFilterBenchmark
{
    private Image _image = null!;
    private Rotate _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new Rotate(45f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Rotate Filter")]
    [BenchmarkCategory("Filters")]
    public Image RotateChromaFx() => _filter.Apply(_image.Clone(), _region);
}
