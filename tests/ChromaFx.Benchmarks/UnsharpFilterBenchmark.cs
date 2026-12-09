using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Sharpening;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class UnsharpFilterBenchmark
{
    private Image _image = null!;
    private Unsharp _unsharp = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _unsharp = new Unsharp(5, 0.5f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Unsharp Filter")]
    [BenchmarkCategory("Filters")]
    public Image UnsharpChromaFx() => _unsharp.Apply(_image.Clone(), _region);
}
