using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Smoothing;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class SnnBlurFilterBenchmark
{
    private const int Width = 256;
    private const int Height = 256;

    private Image _image = null!;
    private SnnBlur _snn = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = new Image(Width, Height);
        _snn = new SnnBlur(2);
        _region = new Rectangle(0, 0, Width, Height);
    }

    [Benchmark(Description = "ChromaFx SnnBlur Filter")]
    public Image SnnBlurChromaFx() => _snn.Apply(_image, _region);
}
