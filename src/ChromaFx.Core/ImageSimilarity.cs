/*
 * Copyright 2026 Ho Tzin Mein
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using ChromaFx.Core.Colors;
using ChromaFx.Core.Simd;

namespace ChromaFx.Core;

/// <summary>
/// Classical image-quality metrics and diff helpers (RGB channels; alpha ignored).
/// Same-size images only — not an <c>IFilter</c>.
/// </summary>
public static class ImageSimilarity
{
    private const double Peak = 255.0;
    private const int SsimWindow = 8;
    private const double SsimK1 = 0.01;
    private const double SsimK2 = 0.03;

    /// <summary>
    /// Mean squared error over RGB channels (per-channel mean).
    /// </summary>
    public static double Mse(Image a, Image b)
    {
        EnsureSameSize(a, b);
        AccumulateRgb(a, b, out var sumSq, out _, out var channelCount, out _);
        return channelCount == 0 ? 0.0 : sumSq / channelCount;
    }

    /// <summary>
    /// Root mean squared error over RGB channels.
    /// </summary>
    public static double Rmse(Image a, Image b) => Math.Sqrt(Mse(a, b));

    /// <summary>
    /// Mean absolute error over RGB channels.
    /// </summary>
    public static double Mae(Image a, Image b)
    {
        EnsureSameSize(a, b);
        AccumulateRgb(a, b, out _, out var sumAbs, out var channelCount, out _);
        return channelCount == 0 ? 0.0 : sumAbs / channelCount;
    }

    /// <summary>
    /// Alias for <see cref="Mae"/>: mean absolute per-channel RGB difference (0–255).
    /// </summary>
    public static double MeanAbsDiff(Image a, Image b) => Mae(a, b);

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> if <paramref name="expected"/> and
    /// <paramref name="actual"/> differ in dimensions or exceed the specified tolerances.
    /// </summary>
    public static void AssertSimilar(
        Image expected,
        Image actual,
        double maxMeanAbsDiff = 0.0,
        double? maxMeanCie76 = null
    )
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);
        if (expected.Width != actual.Width || expected.Height != actual.Height)
            throw new InvalidOperationException(
                $"Image dimensions differ: expected {expected.Width}×{expected.Height}, actual {actual.Width}×{actual.Height}."
            );

        var mae = Mae(expected, actual);
        if (mae > maxMeanAbsDiff)
            throw new InvalidOperationException(
                $"Images differ: MeanAbsDiff {mae:F4} exceeds tolerance {maxMeanAbsDiff:F4}."
            );

        if (maxMeanCie76.HasValue)
        {
            var de = ColorDifference.MeanCie76(expected, actual);
            if (de > maxMeanCie76.Value)
                throw new InvalidOperationException(
                    $"Images differ: MeanCie76 {de:F4} exceeds tolerance {maxMeanCie76.Value:F4}."
                );
        }
    }

    /// <summary>
    /// Peak signal-to-noise ratio for peak 255. Returns <see cref="double.PositiveInfinity"/> when MSE is 0.
    /// </summary>
    public static double Psnr(Image a, Image b)
    {
        var mse = Mse(a, b);
        if (mse <= 0.0)
            return double.PositiveInfinity;
        return 10.0 * Math.Log10((Peak * Peak) / mse);
    }

    /// <summary>
    /// Mean SSIM on Rec.601 luminance over 8×8 windows (stride 1). Identical images → 1.
    /// </summary>
    public static double Ssim(Image a, Image b)
    {
        EnsureSameSize(a, b);
        var w = a.Width;
        var h = a.Height;
        if (w == 0 || h == 0)
            return 1.0;

        var pixelCount = w * h;
        var lumaA = ArrayPool<float>.Shared.Rent(pixelCount);
        var lumaB = ArrayPool<float>.Shared.Rent(pixelCount);
        try
        {
            FillLuma(a, lumaA);
            FillLuma(b, lumaB);

            var win = Math.Min(SsimWindow, Math.Min(w, h));
            if (win < 1)
                return 1.0;

            var c1 = (SsimK1 * Peak) * (SsimK1 * Peak);
            var c2 = (SsimK2 * Peak) * (SsimK2 * Peak);

            return MeanSsimSliding(lumaA, lumaB, w, h, win, c1, c2);
        }
        finally
        {
            ArrayPool<float>.Shared.Return(lumaA);
            ArrayPool<float>.Shared.Return(lumaB);
        }
    }

    /// <summary>
    /// Counts pixels whose RGB differs (alpha ignored).
    /// </summary>
    public static int CountDifferingPixels(Image a, Image b)
    {
        EnsureSameSize(a, b);
        AccumulateRgb(a, b, out _, out _, out _, out var differing);
        return differing;
    }

    /// <summary>
    /// Absolute per-channel RGB difference as a new opaque image (alpha 255).
    /// </summary>
    public static Image CreateDiffImage(Image a, Image b)
    {
        EnsureSameSize(a, b);
        var result = new Image(a.Width, a.Height);
        for (var y = 0; y < a.Height; y++)
        {
            var ra = a.GetRowSpan(y);
            var rb = b.GetRowSpan(y);
            var dest = result.GetRowSpan(y);
            var bytes = MemoryMarshal.AsBytes(dest);
            ByteSimd.AbsDiff(MemoryMarshal.AsBytes(ra), MemoryMarshal.AsBytes(rb), bytes);
            ByteSimd.FillOpaqueAlpha(bytes);
        }

        return result;
    }

    private static void EnsureSameSize(Image a, Image b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Width != b.Width || a.Height != b.Height)
            throw new ArgumentException("Images must have the same width and height.");
    }

    private static void AccumulateRgb(
        Image a,
        Image b,
        out double sumSq,
        out double sumAbs,
        out long channelCount,
        out int differingPixels)
    {
        sumSq = 0;
        sumAbs = 0;
        differingPixels = 0;
        channelCount = (long)a.Width * a.Height * 3;
        for (var y = 0; y < a.Height; y++)
        {
            var ra = a.GetRowSpan(y);
            var rb = b.GetRowSpan(y);
            AccumulateRow(ra, rb, ref sumSq, ref sumAbs, ref differingPixels);
        }
    }

    private static void AccumulateRow(
        ReadOnlySpan<Color> ra,
        ReadOnlySpan<Color> rb,
        ref double sumSq,
        ref double sumAbs,
        ref int differingPixels)
    {
        var i = 0;
        if (Vector128.IsHardwareAccelerated)
        {
            // Process 4 pixels (16 bytes) → widen to int32 channels.
            for (; i <= ra.Length - 4; i += 4)
            {
                var va = Vector128.LoadUnsafe(
                    ref MemoryMarshal.GetReference(MemoryMarshal.AsBytes(ra.Slice(i)))
                );
                var vb = Vector128.LoadUnsafe(
                    ref MemoryMarshal.GetReference(MemoryMarshal.AsBytes(rb.Slice(i)))
                );
                var (a0, a1) = Vector128.Widen(va);
                var (b0, b1) = Vector128.Widen(vb);
                AccumulateWidened(a0, b0, ref sumSq, ref sumAbs, ref differingPixels);
                AccumulateWidened(a1, b1, ref sumSq, ref sumAbs, ref differingPixels);
            }
        }

        for (; i < ra.Length; i++)
        {
            var ca = ra[i];
            var cb = rb[i];
            var dr = ca.R - cb.R;
            var dg = ca.G - cb.G;
            var db = ca.B - cb.B;
            sumSq += (double)dr * dr + (double)dg * dg + (double)db * db;
            sumAbs += Math.Abs(dr) + Math.Abs(dg) + Math.Abs(db);
            if (dr != 0 || dg != 0 || db != 0)
                differingPixels++;
        }
    }

    private static void AccumulateWidened(
        Vector128<ushort> a,
        Vector128<ushort> b,
        ref double sumSq,
        ref double sumAbs,
        ref int differingPixels)
    {
        // a/b hold 8 ushorts = 2 pixels × RGBA. Process as int diffs.
        var (aLo, aHi) = Vector128.Widen(a);
        var (bLo, bHi) = Vector128.Widen(b);
        AccumulateInt4(aLo.AsInt32() - bLo.AsInt32(), ref sumSq, ref sumAbs, ref differingPixels);
        AccumulateInt4(aHi.AsInt32() - bHi.AsInt32(), ref sumSq, ref sumAbs, ref differingPixels);
    }

    private static void AccumulateInt4(
        Vector128<int> diff,
        ref double sumSq,
        ref double sumAbs,
        ref int differingPixels)
    {
        // Lanes: R,G,B,A — zero alpha so horizontal sums ignore it.
        var rgb = diff & Vector128.Create(-1, -1, -1, 0);
        var sq = rgb * rgb;
        sumSq += Vector128.Sum(sq);
        sumAbs += Vector128.Sum(Vector128.Abs(rgb));
        if (!Vector128.EqualsAll(rgb, Vector128<int>.Zero))
            differingPixels++;
    }

    private static void FillLuma(Image image, float[] luma)
    {
        var wr = 0.299f;
        var wg = 0.587f;
        var wb = 0.114f;
        var simdWidth = Vector<float>.Count;
        var useSimd = Vector.IsHardwareAccelerated && image.Width >= simdWidth;
        Span<float> rTmp = useSimd ? stackalloc float[simdWidth] : default;
        Span<float> gTmp = useSimd ? stackalloc float[simdWidth] : default;
        Span<float> bTmp = useSimd ? stackalloc float[simdWidth] : default;
        var vWr = useSimd ? new Vector<float>(wr) : default;
        var vWg = useSimd ? new Vector<float>(wg) : default;
        var vWb = useSimd ? new Vector<float>(wb) : default;

        for (var y = 0; y < image.Height; y++)
        {
            var row = image.GetRowSpan(y);
            var rowBase = y * image.Width;
            var x = 0;
            if (useSimd)
            {
                for (; x <= row.Length - simdWidth; x += simdWidth)
                {
                    for (var j = 0; j < simdWidth; j++)
                    {
                        var c = row[x + j];
                        rTmp[j] = c.R;
                        gTmp[j] = c.G;
                        bTmp[j] = c.B;
                    }

                    var lumaVec =
                        new Vector<float>(rTmp) * vWr
                        + new Vector<float>(gTmp) * vWg
                        + new Vector<float>(bTmp) * vWb;
                    lumaVec.CopyTo(luma.AsSpan(rowBase + x, simdWidth));
                }
            }

            for (; x < row.Length; x++)
            {
                var c = row[x];
                luma[rowBase + x] = wr * c.R + wg * c.G + wb * c.B;
            }
        }
    }

    /// <summary>
    /// Sliding-window SSIM: O(w) column sums per row instead of O(win²) per pixel.
    /// </summary>
    private static double MeanSsimSliding(
        float[] a,
        float[] b,
        int width,
        int height,
        int win,
        double c1,
        double c2
    )
    {
        var maxY = height - win;
        var maxX = width - win;
        if (maxY < 0 || maxX < 0)
            return 1.0;

        var n = (double)(win * win);
        var colA = new double[width];
        var colB = new double[width];
        var colAA = new double[width];
        var colBB = new double[width];
        var colAB = new double[width];

        for (var dy = 0; dy < win; dy++)
        {
            var row = dy * width;
            for (var x = 0; x < width; x++)
            {
                var va = a[row + x];
                var vb = b[row + x];
                colA[x] += va;
                colB[x] += vb;
                colAA[x] += va * va;
                colBB[x] += vb * vb;
                colAB[x] += va * vb;
            }
        }

        double sum = 0;
        var windows = 0;
        for (var y = 0; y <= maxY; y++)
        {
            double sumA = 0,
                sumB = 0,
                sumAA = 0,
                sumBB = 0,
                sumAB = 0;
            for (var dx = 0; dx < win; dx++)
            {
                sumA += colA[dx];
                sumB += colB[dx];
                sumAA += colAA[dx];
                sumBB += colBB[dx];
                sumAB += colAB[dx];
            }

            for (var x = 0; x <= maxX; x++)
            {
                sum += SsimFromSums(sumA, sumB, sumAA, sumBB, sumAB, n, c1, c2);
                windows++;
                if (x == maxX)
                    break;
                var add = x + win;
                sumA += colA[add] - colA[x];
                sumB += colB[add] - colB[x];
                sumAA += colAA[add] - colAA[x];
                sumBB += colBB[add] - colBB[x];
                sumAB += colAB[add] - colAB[x];
            }

            if (y == maxY)
                break;

            var remove = y * width;
            var addRow = (y + win) * width;
            for (var x = 0; x < width; x++)
            {
                var vaOut = a[remove + x];
                var vbOut = b[remove + x];
                var vaIn = a[addRow + x];
                var vbIn = b[addRow + x];
                colA[x] += vaIn - vaOut;
                colB[x] += vbIn - vbOut;
                colAA[x] += vaIn * vaIn - vaOut * vaOut;
                colBB[x] += vbIn * vbIn - vbOut * vbOut;
                colAB[x] += vaIn * vbIn - vaOut * vbOut;
            }
        }

        return windows == 0 ? 1.0 : sum / windows;
    }

    private static double SsimFromSums(
        double sumA,
        double sumB,
        double sumAA,
        double sumBB,
        double sumAB,
        double n,
        double c1,
        double c2
    )
    {
        var meanA = sumA / n;
        var meanB = sumB / n;
        var varA = sumAA / n - meanA * meanA;
        var varB = sumBB / n - meanB * meanB;
        var cov = sumAB / n - meanA * meanB;

        var numerator = (2 * meanA * meanB + c1) * (2 * cov + c2);
        var denominator = (meanA * meanA + meanB * meanB + c1) * (varA + varB + c2);
        return denominator <= 0 ? 1.0 : numerator / denominator;
    }
}
