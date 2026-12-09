using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Filters.Drawing;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class FloodFillFilterBenchmark
{
    private Image _image = null!;
    private FloodFill _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateSolid(new Color(80, 120, 160, 255));
        _filter = new FloodFill(Color.Red, 0, 0);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx FloodFill Filter")]
    [BenchmarkCategory("Filters")]
    public Image FloodFillChromaFx() => _filter.Apply(_image.Clone(), _region);
}
