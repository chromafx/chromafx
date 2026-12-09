using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.Pipelines;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;
using FxRect = ChromaFx.Processing.Numerics.Rectangle;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Matched Gaussian blur on 512² opaque gradient (σ=3, radius ⌈3σ⌉, RGBA).
/// Measures filter work only: restore working buffer from source, then blur
/// (avoids Fx heap Clone vs ImageSharp pooled Clone skewing the ratio).
/// </summary>
[BenchmarkCategory("Compare", "Compare.Blur")]
public class GaussianBlurCompareBenchmark
{
    private const float Sigma = 3f;

    private FxImage _fxSource = null!;
    private FxImage _fxWork = null!;
    private GaussianBlur _fxBlur = null!;
    private FxRect _region;
    private Image<Rgba32> _sharpSource = null!;
    private Image<Rgba32> _sharpWork = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient();
        _fxWork = _fxSource.Clone();
        _fxBlur = new GaussianBlur(Sigma);
        _region = new FxRect(0, 0, _fxSource.Width, _fxSource.Height);
        _sharpSource = BenchImages.CreateImageSharpGradient();
        _sharpWork = _sharpSource.Clone();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _sharpSource.Dispose();
        _sharpWork.Dispose();
    }

    [Benchmark(Baseline = true, Description = "ImageSharp GaussianBlur σ=3")]
    public int ImageSharp()
    {
        RestoreSharp();
        _sharpWork.Mutate(c => c.GaussianBlur(Sigma));
        return _sharpWork.Width;
    }

    [Benchmark(Description = "ChromaFx GaussianBlur σ=3")]
    public int ChromaFx()
    {
        _fxSource.PixelSpan.CopyTo(_fxWork.PixelSpan);
        _fxBlur.Apply(_fxWork, _region);
        return _fxWork.Width;
    }

    private void RestoreSharp()
    {
        _sharpSource.ProcessPixelRows(
            _sharpWork,
            (srcAcc, dstAcc) =>
            {
                for (var y = 0; y < srcAcc.Height; y++)
                    srcAcc.GetRowSpan(y).CopyTo(dstAcc.GetRowSpan(y));
            }
        );
    }
}
