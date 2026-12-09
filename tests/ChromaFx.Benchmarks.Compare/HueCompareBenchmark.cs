using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.ColorMatrix;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;
using FxRect = ChromaFx.Processing.Numerics.Rectangle;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Hue rotate +45° on 512². Filter-only: restore working buffer then hue.
/// Speed/quality peer (matrices may differ slightly).
/// </summary>
[BenchmarkCategory("Compare", "Compare.Color")]
public class HueCompareBenchmark
{
    private const float Degrees = 45f;

    private FxImage _fxSource = null!;
    private FxImage _fxWork = null!;
    private Hue _fxHue = null!;
    private FxRect _region;
    private Image<Rgba32> _sharpSource = null!;
    private Image<Rgba32> _sharpWork = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient();
        _fxWork = _fxSource.Clone();
        _fxHue = new Hue(Degrees);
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

    [Benchmark(Baseline = true, Description = "ImageSharp Hue +45°")]
    public int ImageSharp()
    {
        RestoreSharp();
        _sharpWork.Mutate(c => c.Hue(Degrees));
        return _sharpWork.Width;
    }

    [Benchmark(Description = "ChromaFx Hue +45°")]
    public int ChromaFx()
    {
        _fxSource.PixelSpan.CopyTo(_fxWork.PixelSpan);
        _fxHue.Apply(_fxWork, _region);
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
