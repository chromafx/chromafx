using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.Resampling;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;
using FxRect = ChromaFx.Processing.Numerics.Rectangle;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Vertical flip on 512². Filter-only: restore working buffer then flip.
/// </summary>
[BenchmarkCategory("Compare", "Compare.Transform")]
public class FlipVerticalCompareBenchmark
{
    private FxImage _fxSource = null!;
    private FxImage _fxWork = null!;
    private Flip _fxFlip = null!;
    private FxRect _region;
    private Image<Rgba32> _sharpSource = null!;
    private Image<Rgba32> _sharpWork = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient();
        _fxWork = _fxSource.Clone();
        _fxFlip = new Flip(FlipDirection.Vertical);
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

    [Benchmark(Baseline = true, Description = "ImageSharp Flip Vertical")]
    public int ImageSharp()
    {
        RestoreSharp();
        _sharpWork.Mutate(c => c.Flip(FlipMode.Vertical));
        return _sharpWork.Width;
    }

    [Benchmark(Description = "ChromaFx Flip Vertical")]
    public int ChromaFx()
    {
        _fxSource.PixelSpan.CopyTo(_fxWork.PixelSpan);
        _fxFlip.Apply(_fxWork, _region);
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
