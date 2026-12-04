using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Convolution;
using ChromaFx.Processing.Filters.Pipelines;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class NormalMapFilterBenchmark
{
    private const int Width = 512;
    private const int Height = 512;

    private Image _image = null!;
    private NormalMap _normalMap = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = new Image(Width, Height);
        _normalMap = new NormalMap(XDirection.LeftToRight, YDirection.TopToBottom);
        _region = new Rectangle(0, 0, Width, Height);
    }

    [Benchmark(Description = "ChromaFx NormalMap Filter")]
    public Image NormalMapChromaFx() => _normalMap.Apply(_image, _region);
}
