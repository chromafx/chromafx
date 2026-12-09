using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Filters.Binary;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class NonMaximalSuppressionBenchmark
{
    private Image _image = null!;
    private NonMaximalSuppression _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new NonMaximalSuppression(Color.Black, Color.White, 0.5f, 0.3f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx NonMaximalSuppression Filter")]
    [BenchmarkCategory("Filters")]
    public Image NonMaximalSuppressionChromaFx() => _filter.Apply(_image.Clone(), _region);
}
