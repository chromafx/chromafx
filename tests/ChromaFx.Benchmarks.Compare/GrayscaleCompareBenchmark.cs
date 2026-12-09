using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.ColorMatrix;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;
using FxRect = ChromaFx.Processing.Numerics.Rectangle;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// BT.709 grayscale on 512² (Fx fluent default / ImageSharp default mode).
/// Filter-only: restore working buffer then grayscale.
/// </summary>
[BenchmarkCategory("Compare", "Compare.Color")]
public class GrayscaleCompareBenchmark
{
    private FxImage _fxSource = null!;
    private FxImage _fxWork = null!;
    private Grayscale709 _fxGray = null!;
    private FxRect _region;
    private Image<Rgba32> _sharpSource = null!;
    private Image<Rgba32> _sharpWork = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient();
        _fxWork = _fxSource.Clone();
        _fxGray = new Grayscale709();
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

    [Benchmark(Baseline = true, Description = "ImageSharp Grayscale BT.709")]
    public int ImageSharp()
    {
        RestoreSharp();
        _sharpWork.Mutate(c => c.Grayscale(GrayscaleMode.Bt709));
        return _sharpWork.Width;
    }

    [Benchmark(Description = "ChromaFx Grayscale709")]
    public int ChromaFx()
    {
        _fxSource.PixelSpan.CopyTo(_fxWork.PixelSpan);
        _fxGray.Apply(_fxWork, _region);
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
