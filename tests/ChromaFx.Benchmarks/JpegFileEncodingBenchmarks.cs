using BenchmarkDotNet.Attributes;
using ChromaFx.Core;

namespace ChromaFx.Benchmarks;

public class JpegFileEncodingBenchmarks
{
    private Image _image = null!;

    [GlobalSetup]
    public void Setup()
    {
        _image = BenchImages.CreateGradient();
    }

    [Benchmark(Description = "ChromaFx JPEG Encode (Format.File)")]
    [BenchmarkCategory("Codecs")]
    public void EncodeChromaFx()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var file = new IO.Formats.Jpeg.Format.File();
        file.Write(writer, _image);
    }
}
