using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Benchmarks;

public class GlowFilterBenchmark
{
    private const int Width = 512;
    private const int Height = 512;

    private Image _image = null!;
    private Glow _glow = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = new Image(Width, Height);
        _glow = new Glow(Color.White, 0.5f, 0.5f);
        _region = new Rectangle(0, 0, Width, Height);
    }

    [Benchmark(Description = "ChromaFx Glow Filter")]
    public Image GlowChromaFx() => _glow.Apply(_image, _region);
}
