using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Filters.Pipelines;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class CannyEdgeDetectionBenchmark
{
    private Image _image = null!;
    private CannyEdgeDetection _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new CannyEdgeDetection(Color.Black, Color.White, 0.5f, 0.3f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx CannyEdgeDetection Filter")]
    [BenchmarkCategory("Filters")]
    public Image CannyChromaFx() => _filter.Apply(_image.Clone(), _region);
}
