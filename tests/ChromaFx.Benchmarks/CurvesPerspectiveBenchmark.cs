using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Normalization;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class CurvesPerspectiveBenchmark
{
    private Image _image = null!;
    private Curves _curves = null!;
    private Perspective _perspective = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _curves = new Curves(0.05f, 0.5f, 0.95f);
        _perspective = new Perspective(0.15f, 0.1f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark]
    [BenchmarkCategory("Filters")]
    public Image Curves() => _curves.Apply(_image.Clone(), _region);

    [Benchmark]
    [BenchmarkCategory("Filters")]
    public Image Perspective() => _perspective.Apply(_image.Clone(), _region);
}
