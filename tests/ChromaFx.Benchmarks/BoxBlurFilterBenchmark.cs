using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Convolution;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class BoxBlurFilterBenchmark
{
    private Image _image = null!;
    private BoxBlur _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new BoxBlur(5);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx BoxBlur Filter")]
    [BenchmarkCategory("Filters")]
    public Image BoxBlurChromaFx() => _filter.Apply(_image.Clone(), _region);
}
