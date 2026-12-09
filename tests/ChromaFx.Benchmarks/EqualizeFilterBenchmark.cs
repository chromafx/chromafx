using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Normalization;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class EqualizeFilterBenchmark
{
    private Image _image = null!;
    private Equalize _equalize = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _equalize = new Equalize();
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Equalize Filter")]
    [BenchmarkCategory("Filters")]
    public Image EqualizeChromaFx() => _equalize.Apply(_image.Clone(), _region);
}
