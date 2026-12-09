using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.IO;
using ChromaFx.IO.Encoders;

namespace ChromaFx.Benchmarks;

public class TgaFileEncodingDecodingBenchmarks
{
    private Image _image = null!;
    private byte[] _encoded = null!;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
        using var stream = new MemoryStream();
        _image.Save(stream, new TgaEncoder());
        _encoded = stream.ToArray();
    }

    [Benchmark(Description = "ChromaFx TGA Encode (Image.Save)")]
    [BenchmarkCategory("Codecs")]
    public void EncodeChromaFx()
    {
        using var stream = new MemoryStream();
        _image.Save(stream, new TgaEncoder());
    }

    [Benchmark(Description = "ChromaFx TGA Decode (Image.Load)")]
    [BenchmarkCategory("Codecs")]
    public void DecodeChromaFx()
    {
        using var stream = new MemoryStream(_encoded);
        _ = Image.Load(stream);
    }
}
