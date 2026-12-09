using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class QuantizeFilterBenchmark
{
    private Image _image = null!;
    private Quantize _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new Quantize(64, DitherMethod.None);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Quantize Filter")]
    [BenchmarkCategory("Filters")]
    public Image QuantizeChromaFx() => _filter.Apply(_image.Clone(), _region);
}
