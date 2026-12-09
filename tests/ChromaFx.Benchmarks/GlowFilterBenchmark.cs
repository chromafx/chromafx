using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class GlowFilterBenchmark
{
    private Image _image = null!;
    private Glow _glow = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _glow = new Glow(Color.White, 0.5f, 0.5f);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx Glow Filter")]
    [BenchmarkCategory("Filters")]
    public Image GlowChromaFx() => _glow.Apply(_image.Clone(), _region);
}
