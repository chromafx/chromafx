using BenchmarkDotNet.Attributes;
using ChromaFx.Core;
using ChromaFx.Core.Colors;

namespace ChromaFx.Benchmarks;

public class ImageSimilarityBenchmark
{
    private const int Width = 256;
    private const int Height = 256;

    private Image _a = null!;
    private Image _b = null!;

    [GlobalSetup]
    public void Setup()
    {
        _a = BenchImages.CreateSolid(new Color(40, 80, 120, 255), Width, Height);
        _b = BenchImages.CreateSolid(new Color(42, 78, 118, 255), Width, Height);
    }

    [Benchmark]
    [BenchmarkCategory("Similarity")]
    public double Mse() => ImageSimilarity.Mse(_a, _b);

    [Benchmark]
    [BenchmarkCategory("Similarity")]
    public double Ssim() => ImageSimilarity.Ssim(_a, _b);

    [Benchmark]
    [BenchmarkCategory("Similarity")]
    public double MeanCie76() => ColorDifference.MeanCie76(_a, _b);
}
