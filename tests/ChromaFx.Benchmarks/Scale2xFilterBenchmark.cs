using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.PixelArt.Filters;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class Scale2xFilterBenchmark
{
    private Image _image = null!;
    private Scale2x _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        // Smaller source: Scale2x doubles both dimensions.
        _image = BenchImages.CreateGradient(256, 256);
        _filter = new Scale2x();
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Scale2x Filter")]
    [BenchmarkCategory("PixelArt")]
    public Image Scale2xChromaFx() => _filter.Apply(_image.Clone(), _region);
}
