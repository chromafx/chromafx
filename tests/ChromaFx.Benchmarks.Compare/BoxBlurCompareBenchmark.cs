using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.Convolution;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;
using FxRect = ChromaFx.Processing.Numerics.Rectangle;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Matched box blur on 512² (Fx size 5 ≡ IS radius 2). Filter-only: restore then blur.
/// Fx preserves alpha; IS blurs it — opaque sources for RGB parity.
/// </summary>
[BenchmarkCategory("Compare", "Compare.Blur")]
public class BoxBlurCompareBenchmark
{
    private const int FxSize = 5;
    private const int SharpRadius = 2;

    private FxImage _fxSource = null!;
    private FxImage _fxWork = null!;
    private BoxBlur _fxBlur = null!;
    private FxRect _region;
    private Image<Rgba32> _sharpSource = null!;
    private Image<Rgba32> _sharpWork = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient();
        _fxWork = _fxSource.Clone();
        _fxBlur = new BoxBlur(FxSize);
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

    [Benchmark(Baseline = true, Description = "ImageSharp BoxBlur radius 2")]
    public int ImageSharp()
    {
        RestoreSharp();
        _sharpWork.Mutate(c => c.BoxBlur(SharpRadius));
        return _sharpWork.Width;
    }

    [Benchmark(Description = "ChromaFx BoxBlur size 5")]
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
