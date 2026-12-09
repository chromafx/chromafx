using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Pipelines;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class GaussianBlurFilterBenchmark
{
    private Image _image = null!;
    private GaussianBlur _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new GaussianBlur(5);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx GaussianBlur Filter")]
    [BenchmarkCategory("Filters")]
    public Image GaussianBlurChromaFx() => _filter.Apply(_image.Clone(), _region);
}
