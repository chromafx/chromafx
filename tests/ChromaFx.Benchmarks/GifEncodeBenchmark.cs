using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.IO;
using ChromaFx.IO.Encoders;

namespace ChromaFx.Benchmarks;

public class GifEncodeBenchmark
{
    private Image _image = null!;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
    }

    [Benchmark(Description = "ChromaFx GIF Encode (Image.Save)")]
    [BenchmarkCategory("Codecs")]
    public void EncodeChromaFx()
    {
        using var stream = new MemoryStream();
        _image.Save(stream, new GifEncoder());
    }
}
