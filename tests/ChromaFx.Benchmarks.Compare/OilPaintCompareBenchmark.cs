using BenchmarkDotNet.Attributes;
using ChromaFx.Processing.Filters.Effects;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;
using FxRect = ChromaFx.Processing.Numerics.Rectangle;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// Oil paint on 512². Fx <c>radius=3, levels=20</c> vs ImageSharp
/// <c>levels=20, brushSize=7</c> (2r+1 neighborhood). Speed peer — algorithms differ.
/// </summary>
[BenchmarkCategory("Compare", "Compare.Effects")]
public class OilPaintCompareBenchmark
{
    private const int Radius = 3;
    private const int Levels = 20;
    private const int BrushSize = Radius * 2 + 1;

    private FxImage _fxSource = null!;
    private FxImage _fxWork = null!;
    private OilPaint _fxOil = null!;
    private FxRect _region;
    private Image<Rgba32> _sharpSource = null!;
    private Image<Rgba32> _sharpWork = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fxSource = BenchImages.CreateChromaFxGradient();
        _fxWork = _fxSource.Clone();
        _fxOil = new OilPaint(Radius, Levels);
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

    [Benchmark(Baseline = true, Description = "ImageSharp OilPaint levels=20 brush=7")]
    public int ImageSharp()
    {
        RestoreSharp();
        _sharpWork.Mutate(c => c.OilPaint(Levels, BrushSize));
        return _sharpWork.Width;
    }

    [Benchmark(Description = "ChromaFx OilPaint r=3 levels=20")]
    public int ChromaFx()
    {
        _fxSource.PixelSpan.CopyTo(_fxWork.PixelSpan);
        _fxOil.Apply(_fxWork, _region);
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
