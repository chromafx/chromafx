using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Sharpening;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class UnsharpFilterBenchmark
{
    private const int Width = 512;
    private const int Height = 512;

    private Image _image = null!;
    private Unsharp _unsharp = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = new Image(Width, Height);
        _unsharp = new Unsharp(5, 0.5f);
        _region = new Rectangle(0, 0, Width, Height);
    }

    [Benchmark(Description = "ChromaFx Unsharp Filter")]
    public Image UnsharpChromaFx() => _unsharp.Apply(_image, _region);
}
