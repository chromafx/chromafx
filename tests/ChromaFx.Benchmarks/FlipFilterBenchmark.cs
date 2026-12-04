using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class FlipFilterBenchmark
{
    private const int Width = 512;
    private const int Height = 512;

    private Image _image = null!;
    private Flip _flip = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = new Image(Width, Height);
        _flip = new Flip(FlipDirection.Horizontal | FlipDirection.Vertical);
        _region = new Rectangle(0, 0, Width, Height);
    }

    [Benchmark(Description = "ChromaFx Flip NearestNeighbor")]
    public Image FlipChromaFx() => _flip.Apply(_image, _region);
}
