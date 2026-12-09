using ChromaFx.Processing.Filters.ColorMatrix;
using ChromaFx.Processing.Filters.Convolution;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Filters.Pipelines;
using ChromaFx.Processing.Filters.Resampling;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using FxImage = ChromaFx.Core.Image;
using FxRect = ChromaFx.Processing.Numerics.Rectangle;

namespace ChromaFx.Benchmarks.Compare;

/// <summary>
/// One-shot RGB parity check vs ImageSharp (opaque gradients). Run with
/// <c>--fairness-probe</c> instead of BenchmarkDotNet filters.
/// </summary>
internal static class FairnessProbe
{
    public static void Run()
    {
        const int n = 256;
        const float sigma = 3f;

        var fx = BenchImages.CreateChromaFxGradient(n, n);
        var sharp = BenchImages.CreateImageSharpGradient(n, n);
        var region = new FxRect(0, 0, n, n);

        var fxG = fx.Clone();
        new GaussianBlur(sigma).Apply(fxG, region);
        using (var sG = sharp.Clone())
        {
            sG.Mutate(c => c.GaussianBlur(sigma));
            Report("Gaussian σ=3", fxG, sG);
        }

        var fxB = fx.Clone();
        new BoxBlur(5).Apply(fxB, region);
        using (var sB = sharp.Clone())
        {
            sB.Mutate(c => c.BoxBlur(2));
            Report("BoxBlur 5≡r2", fxB, sB);
        }

        var fxNn = new Resize(64, 64, ResamplingFilter.NearestNeighbor).CreateFrom(fx);
        using (var sNn = sharp.Clone())
        {
            sNn.Mutate(c => c.Resize(64, 64, KnownResamplers.NearestNeighbor));
            Report("Resize NN 256→64", fxNn, sNn);
        }

        var fxBl = new Resize(64, 64, ResamplingFilter.Bilinear).CreateFrom(fx);
        using (var sBl = sharp.Clone())
        {
            sBl.Mutate(c => c.Resize(64, 64, KnownResamplers.Triangle));
            Report("Resize Bilinear/Triangle 256→64", fxBl, sBl);
        }

        var fxBc = new Resize(64, 64, ResamplingFilter.Bicubic).CreateFrom(fx);
        using (var sBc = sharp.Clone())
        {
            sBc.Mutate(c => c.Resize(64, 64, KnownResamplers.Bicubic));
            Report("Resize Bicubic 256→64", fxBc, sBc);
        }

        var fxL = new Resize(64, 64, ResamplingFilter.Lanczos3).CreateFrom(fx);
        using (var sL = sharp.Clone())
        {
            sL.Mutate(c => c.Resize(64, 64, KnownResamplers.Lanczos3));
            Report("Resize Lanczos3 256→64", fxL, sL);
        }

        var fxFh = fx.Clone();
        new Flip(FlipDirection.Horizontal).Apply(fxFh, region);
        using (var sFh = sharp.Clone())
        {
            sFh.Mutate(c => c.Flip(FlipMode.Horizontal));
            Report("Flip Horizontal", fxFh, sFh);
        }

        var fxFv = fx.Clone();
        new Flip(FlipDirection.Vertical).Apply(fxFv, region);
        using (var sFv = sharp.Clone())
        {
            sFv.Mutate(c => c.Flip(FlipMode.Vertical));
            Report("Flip Vertical", fxFv, sFv);
        }

        var fxInv = fx.Clone();
        new Invert().Apply(fxInv, region);
        using (var sInv = sharp.Clone())
        {
            sInv.Mutate(c => c.Invert());
            Report("Invert", fxInv, sInv);
        }

        var fxGray = fx.Clone();
        new Grayscale709().Apply(fxGray, region);
        using (var sGray = sharp.Clone())
        {
            sGray.Mutate(c => c.Grayscale(GrayscaleMode.Bt709));
            Report("Grayscale BT.709", fxGray, sGray);
        }

        var fxHue = fx.Clone();
        new Hue(45f).Apply(fxHue, region);
        using (var sHue = sharp.Clone())
        {
            sHue.Mutate(c => c.Hue(45f));
            Report("Hue +45°", fxHue, sHue);
        }

        var fxOil = fx.Clone();
        new OilPaint(3, 20).Apply(fxOil, region);
        using (var sOil = sharp.Clone())
        {
            sOil.Mutate(c => c.OilPaint(20, 7));
            Report("OilPaint r3/brush7 levels=20", fxOil, sOil);
        }

        sharp.Dispose();
    }

    private static void Report(string label, FxImage fx, Image<Rgba32> sharp)
    {
        long exact = 0,
            sse = 0,
            abs = 0;
        var pixels = fx.Width * fx.Height;
        for (var y = 0; y < fx.Height; y++)
        {
            var row = fx.GetRowSpan(y);
            for (var x = 0; x < fx.Width; x++)
            {
                var a = row[x];
                var b = sharp[x, y];
                int dr = a.R - b.R,
                    dg = a.G - b.G,
                    db = a.B - b.B;
                if (dr == 0 && dg == 0 && db == 0)
                    exact++;
                sse += dr * dr + dg * dg + db * db;
                abs += Math.Abs(dr) + Math.Abs(dg) + Math.Abs(db);
            }
        }

        Console.WriteLine(
            $"{label}: exact={100.0 * exact / pixels:F2}%  mae={abs / (double)(pixels * 3):F3}  rmse={Math.Sqrt(sse / (double)(pixels * 3)):F3}"
        );
    }
}
