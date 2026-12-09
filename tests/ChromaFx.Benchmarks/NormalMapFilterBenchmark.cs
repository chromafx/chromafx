using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Convolution;
using ChromaFx.Processing.Filters.Pipelines;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class NormalMapFilterBenchmark
{
    private Image _image = null!;
    private NormalMap _normalMap = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _normalMap = new NormalMap(XDirection.LeftToRight, YDirection.TopToBottom);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx NormalMap Filter")]
    [BenchmarkCategory("Filters")]
    public Image NormalMapChromaFx() => _normalMap.Apply(_image.Clone(), _region);
}
