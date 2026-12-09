using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Smoothing;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class SnnBlurFilterBenchmark
{
    private Image _image = null!;
    private SnnBlur _snn = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient(256, 256);
        _snn = new SnnBlur(2);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx SnnBlur Filter")]
    [BenchmarkCategory("Filters")]
    public Image SnnBlurChromaFx() => _snn.Apply(_image.Clone(), _region);
}
