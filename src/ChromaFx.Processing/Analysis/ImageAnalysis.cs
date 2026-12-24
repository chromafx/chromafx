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

using ChromaFx.Core;

namespace ChromaFx.Processing.Analysis;

/// <summary>
/// Whole-image analysis helpers (read-only; never modify the image).
/// </summary>
public static class ImageAnalysis
{
    private const int ThumbnailLongSide = 64;
    private const int SurroundRadius = 3;
    private const float SalientPercentile = 0.85f;

    /// <summary>
    /// Estimates where the main subject is, for auto-centering lighting, vignettes, or crops.
    /// Works on a fixed 64-pixel thumbnail, so the result is resolution-independent and cheap.
    /// Saliency combines local contrast, color distinctiveness from the frame average, and
    /// saturation, with a weak center prior. Deterministic for identical input.
    /// </summary>
    /// <param name="image">Image to analyze (not modified).</param>
    /// <param name="skinBoost">
    /// When true, pixels in a typical skin-tone chroma range get extra weight (useful for portraits).
    /// Off by default.
    /// </param>
    public static SubjectEstimate EstimateSubject(Image image, bool skinBoost = false)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.Width <= 0 || image.Height <= 0)
            return SubjectEstimate.Centered;

        var scale = (float)ThumbnailLongSide / Math.Max(image.Width, image.Height);
        var tw = Math.Max(1, (int)MathF.Round(image.Width * Math.Min(1f, scale)));
        var th = Math.Max(1, (int)MathF.Round(image.Height * Math.Min(1f, scale)));
        var n = tw * th;

        var r = new float[n];
        var g = new float[n];
        var b = new float[n];
        BoxDownsample(image, tw, th, r, g, b);

        var luma = new float[n];
        float meanR = 0, meanG = 0, meanB = 0;
        for (var i = 0; i < n; i++)
        {
            luma[i] = 0.2126f * r[i] + 0.7152f * g[i] + 0.0722f * b[i];
            meanR += r[i];
            meanG += g[i];
            meanB += b[i];
        }

        meanR /= n;
        meanG /= n;
        meanB /= n;

        var surround = BoxMean(luma, tw, th, SurroundRadius);
        var saliency = new float[n];
        var maxContrast = 1e-6f;
        var maxDistinct = 1e-6f;
        var contrast = new float[n];
        var distinct = new float[n];
        for (var i = 0; i < n; i++)
        {
            contrast[i] = MathF.Abs(luma[i] - surround[i]);
            var dr = r[i] - meanR;
            var dg = g[i] - meanG;
            var db = b[i] - meanB;
            distinct[i] = MathF.Sqrt(dr * dr + dg * dg + db * db);
            maxContrast = MathF.Max(maxContrast, contrast[i]);
            maxDistinct = MathF.Max(maxDistinct, distinct[i]);
        }

        // Flat image: nothing stands out.
        if (maxContrast < 2f && maxDistinct < 4f)
            return SubjectEstimate.Centered;

        for (var y = 0; y < th; y++)
        {
            var py = (y + 0.5f) / th - 0.5f;
            for (var x = 0; x < tw; x++)
            {
                var i = y * tw + x;
                var px = (x + 0.5f) / tw - 0.5f;
                var centerPrior = MathF.Exp(-(px * px + py * py) / (2f * 0.35f * 0.35f));
                var max = MathF.Max(r[i], MathF.Max(g[i], b[i]));
                var min = MathF.Min(r[i], MathF.Min(g[i], b[i]));
                var saturation = max > 0f ? (max - min) / max : 0f;

                var s =
                    0.45f * (contrast[i] / maxContrast)
                    + 0.45f * (distinct[i] / maxDistinct)
                    + 0.1f * saturation;
                s *= 0.7f + 0.3f * centerPrior;
                if (skinBoost && IsSkinTone(r[i], g[i], b[i]))
                    s *= 2f;
                saliency[i] = s;
            }
        }

        var threshold = Percentile(saliency, SalientPercentile);
        double sumW = 0, sumX = 0, sumY = 0;
        for (var y = 0; y < th; y++)
        {
            for (var x = 0; x < tw; x++)
            {
                var w = Weight(saliency[y * tw + x], threshold);
                if (w <= 0f)
                    continue;
                sumW += w;
                sumX += w * ((x + 0.5) / tw);
                sumY += w * ((y + 0.5) / th);
            }
        }

        if (sumW <= 1e-9)
            return SubjectEstimate.Centered;

        var cx = (float)(sumX / sumW);
        var cy = (float)(sumY / sumW);

        double spread = 0;
        for (var y = 0; y < th; y++)
        {
            for (var x = 0; x < tw; x++)
            {
                var w = Weight(saliency[y * tw + x], threshold);
                if (w <= 0f)
                    continue;
                var dx = (x + 0.5) / tw - cx;
                var dy = (y + 0.5) / th - cy;
                spread += w * (dx * dx + dy * dy);
            }
        }

        // RMS spread of a uniform unit square about its center is ~0.41; a compact subject is far smaller.
        var rms = (float)Math.Sqrt(spread / sumW);
        var confidence = Math.Clamp(1f - rms / 0.41f, 0f, 1f);
        return new SubjectEstimate(Math.Clamp(cx, 0f, 1f), Math.Clamp(cy, 0f, 1f), confidence);
    }

    // Squared excess over the threshold so the centroid favors the most salient region over a
    // spread of moderately salient ones.
    private static float Weight(float saliency, float threshold)
    {
        var excess = saliency - threshold;
        return excess > 0f ? excess * excess : 0f;
    }

    private static void BoxDownsample(Image image, int tw, int th, float[] r, float[] g, float[] b)
    {
        for (var ty = 0; ty < th; ty++)
        {
            var y0 = (int)((long)ty * image.Height / th);
            var y1 = Math.Max(y0 + 1, (int)((long)(ty + 1) * image.Height / th));
            for (var tx = 0; tx < tw; tx++)
            {
                var x0 = (int)((long)tx * image.Width / tw);
                var x1 = Math.Max(x0 + 1, (int)((long)(tx + 1) * image.Width / tw));
                long sr = 0, sg = 0, sb = 0;
                for (var y = y0; y < y1; y++)
                {
                    var row = image.GetRowSpan(y);
                    for (var x = x0; x < x1; x++)
                    {
                        var p = row[x];
                        sr += p.R;
                        sg += p.G;
                        sb += p.B;
                    }
                }

                var count = (float)((y1 - y0) * (x1 - x0));
                var i = ty * tw + tx;
                r[i] = sr / count;
                g[i] = sg / count;
                b[i] = sb / count;
            }
        }
    }

    private static float[] BoxMean(float[] src, int w, int h, int radius)
    {
        var dst = new float[src.Length];
        for (var y = 0; y < h; y++)
        {
            var yStart = Math.Max(0, y - radius);
            var yEnd = Math.Min(h - 1, y + radius);
            for (var x = 0; x < w; x++)
            {
                var xStart = Math.Max(0, x - radius);
                var xEnd = Math.Min(w - 1, x + radius);
                var sum = 0f;
                for (var yy = yStart; yy <= yEnd; yy++)
                {
                    var row = yy * w;
                    for (var xx = xStart; xx <= xEnd; xx++)
                        sum += src[row + xx];
                }

                dst[y * w + x] = sum / ((yEnd - yStart + 1) * (xEnd - xStart + 1));
            }
        }

        return dst;
    }

    private static float Percentile(float[] values, float p)
    {
        var sorted = (float[])values.Clone();
        Array.Sort(sorted);
        var index = Math.Clamp((int)(p * (sorted.Length - 1)), 0, sorted.Length - 1);
        return sorted[index];
    }

    // BT.601 YCbCr skin box (Chai & Ngan): Cb 77–127, Cr 133–173.
    private static bool IsSkinTone(float r, float g, float b)
    {
        var cb = 128f - 0.168736f * r - 0.331264f * g + 0.5f * b;
        var cr = 128f + 0.5f * r - 0.418688f * g - 0.081312f * b;
        return cb is >= 77f and <= 127f && cr is >= 133f and <= 173f;
    }
}
