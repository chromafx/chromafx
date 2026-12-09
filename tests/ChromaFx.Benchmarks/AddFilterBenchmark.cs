using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Arithmetic;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class AddFilterBenchmark
{
    private Image _image = null!;
    private Add _addFilter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        var secondImage = BenchImages.CreateGradient();
        _addFilter = new Add(secondImage);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Add Filter")]
    [BenchmarkCategory("Filters")]
    public Image AddChromaFx() => _addFilter.Apply(_image.Clone(), _region);
}
