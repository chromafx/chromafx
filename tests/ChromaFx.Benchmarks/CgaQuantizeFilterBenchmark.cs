using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Processing.Numerics;
using ChromaFx.Retro.Filters;

namespace ChromaFx.Benchmarks;

public class CgaQuantizeFilterBenchmark
{
    private Image _image = null!;
    private CgaQuantize _filter = null!;
    private Rectangle _region;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        _filter = new CgaQuantize(CgaPaletteMode.Palette1High);
        _region = BenchImages.FullRegion(_image);
    }

    [Benchmark(Description = "ChromaFx CgaQuantize Filter")]
    [BenchmarkCategory("Retro")]
    public Image CgaQuantizeChromaFx() => _filter.Apply(_image.Clone(), _region);
}
