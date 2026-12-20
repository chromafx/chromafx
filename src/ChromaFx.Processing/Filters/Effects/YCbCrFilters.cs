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

#nullable enable

using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Effects;

/// <summary>
/// Chroma subsampling pattern for <see cref="ChromaSubsample"/>.
/// </summary>
public enum ChromaSubsamplingMode
{
    /// <summary>4:2:0 subsampling (2×2 chroma blocks).</summary>
    Ratio420 = 0,

    /// <summary>4:2:2 subsampling (2×1 horizontal chroma blocks).</summary>
    Ratio422 = 1,

    /// <summary>4:1:1 subsampling (4×1 horizontal chroma blocks; NTSC/DV style).</summary>
    Ratio411 = 2,
}

internal static class YCbCrColor
{
    public static void FromRgb(Color c, out float y, out float cb, out float cr)
    {
        y = 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;
        cb = -0.168736f * c.R - 0.331264f * c.G + 0.5f * c.B + 128f;
        cr = 0.5f * c.R - 0.418688f * c.G - 0.081312f * c.B + 128f;
    }

    public static Color ToRgb(float y, float cb, float cr, byte alpha)
    {
        var cbShift = cb - 128f;
        var crShift = cr - 128f;
        var r = y + 1.402f * crShift;
        var g = y - 0.344136f * cbShift - 0.714136f * crShift;
        var b = y + 1.772f * cbShift;
        return new Color(
            (byte)Math.Clamp((int)(r + 0.5f), 0, 255),
            (byte)Math.Clamp((int)(g + 0.5f), 0, 255),
            (byte)Math.Clamp((int)(b + 0.5f), 0, 255),
            alpha
        );
    }
}

/// <summary>
/// Horizontally smears chroma (Cb/Cr) while preserving full-resolution luma (Y), simulating analog VHS/composite bleed.
/// </summary>
public sealed class ChromaBleed(int radius = 3, float amount = 1f) : IFilter, IFilterInfo
{
    /// <summary>Horizontal blur radius in pixels.</summary>
    public int Radius { get; } = Math.Clamp(radius, 0, 64);

    /// <summary>Blend strength (0–1).</summary>
    public float Amount { get; } = Math.Clamp(amount, 0f, 1f);

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (Radius <= 0 || Amount <= 0f || image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var w = targetLocation.Width;
        var radius = Radius;
        var amount = Amount;
        var invAmount = 1f - amount;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                var yBuf = FilterBufferPool.RentFloat(w);
                var cbBuf = FilterBufferPool.RentFloat(w);
                var crBuf = FilterBufferPool.RentFloat(w);
                try
                {
                    for (var i = 0; i < w; i++)
                        YCbCrColor.FromRgb(row[targetLocation.Left + i], out yBuf[i], out cbBuf[i], out crBuf[i]);

                    for (var i = 0; i < w; i++)
                    {
                        var x0 = Math.Max(0, i - radius);
                        var x1 = Math.Min(w - 1, i + radius);
                        var count = x1 - x0 + 1;
                        float sumCb = 0f, sumCr = 0f;
                        for (var k = x0; k <= x1; k++)
                        {
                            sumCb += cbBuf[k];
                            sumCr += crBuf[k];
                        }

                        var newCb = cbBuf[i] * invAmount + (sumCb / count) * amount;
                        var newCr = crBuf[i] * invAmount + (sumCr / count) * amount;
                        var px = targetLocation.Left + i;
                        row[px] = YCbCrColor.ToRgb(yBuf[i], newCb, newCr, row[px].A);
                    }
                }
                finally
                {
                    FilterBufferPool.Return(yBuf);
                    FilterBufferPool.Return(cbBuf);
                    FilterBufferPool.Return(crBuf);
                }
            }
        );

        return image;
    }
}

/// <summary>
/// Adds noise to chroma (Cb/Cr) channels only while keeping luma (Y) intact.
/// </summary>
public sealed class ChromaNoise(float amount = 0.15f, int? seed = null) : IFilter, IFilterInfo
{
    /// <summary>Noise amplitude (0–1; scaled to ±128 chroma levels).</summary>
    public float Amount { get; } = Math.Clamp(amount, 0f, 1f);

    /// <summary>Optional seed for deterministic output across runs and threads.</summary>
    public int? Seed { get; } = seed;

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => Seed.HasValue;

    /// <inheritdoc />
    public bool UsesSeed => true;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (Amount <= 0f || image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var baseSeed = (uint)(Seed ?? System.Random.Shared.Next());
        var scale = Amount * 128f;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    ref var p = ref row[x];
                    YCbCrColor.FromRgb(p, out var luma, out var cb, out var cr);
                    var nCb = HashSigned(baseSeed, x, y, 0) * scale;
                    var nCr = HashSigned(baseSeed, x, y, 1) * scale;
                    p = YCbCrColor.ToRgb(
                        luma,
                        Math.Clamp(cb + nCb, 0f, 255f),
                        Math.Clamp(cr + nCr, 0f, 255f),
                        p.A
                    );
                }
            }
        );

        return image;
    }

    private static float HashSigned(uint seed, int x, int y, uint channel)
    {
        var h = seed ^ ((uint)x * 374761393u) ^ ((uint)y * 668265263u) ^ (channel * 2246822519u);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        return (h / (float)uint.MaxValue) * 2f - 1f;
    }
}

/// <summary>
/// Unsharp mask applied strictly to the luma (Y) channel, avoiding color fringing on chroma.
/// </summary>
public sealed class LumaSharpen(float amount = 0.6f, int radius = 1) : IFilter, IFilterInfo
{
    /// <summary>Sharpening strength (≥ 0).</summary>
    public float Amount { get; } = Math.Max(0f, amount);

    /// <summary>Box-blur radius used to compute the luma unsharp mask (1–16).</summary>
    public int Radius { get; } = Math.Clamp(radius, 1, 16);

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (Amount <= 0f || image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var w = targetLocation.Width;
        var h = targetLocation.Height;
        var len = w * h;
        var yPlane = FilterBufferPool.RentFloat(len);
        var tmpPlane = FilterBufferPool.RentFloat(len);
        var blurPlane = FilterBufferPool.RentFloat(len);
        var r = Radius;
        var amount = Amount;

        try
        {
            for (var py = 0; py < h; py++)
            {
                var row = image.GetRowSpan(targetLocation.MinY + py);
                var rowOff = py * w;
                for (var px = 0; px < w; px++)
                {
                    var c = row[targetLocation.Left + px];
                    yPlane[rowOff + px] = 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;
                }
            }

            // Horizontal box blur
            for (var py = 0; py < h; py++)
            {
                var rowOff = py * w;
                for (var px = 0; px < w; px++)
                {
                    var x0 = Math.Max(0, px - r);
                    var x1 = Math.Min(w - 1, px + r);
                    float sum = 0f;
                    for (var k = x0; k <= x1; k++)
                        sum += yPlane[rowOff + k];
                    tmpPlane[rowOff + px] = sum / (x1 - x0 + 1);
                }
            }

            // Vertical box blur
            for (var py = 0; py < h; py++)
            {
                var y0 = Math.Max(0, py - r);
                var y1 = Math.Min(h - 1, py + r);
                var count = y1 - y0 + 1;
                var rowOff = py * w;
                for (var px = 0; px < w; px++)
                {
                    float sum = 0f;
                    for (var k = y0; k <= y1; k++)
                        sum += tmpPlane[k * w + px];
                    blurPlane[rowOff + px] = sum / count;
                }
            }

            FilterParallelism.ForRows(
                targetLocation,
                y =>
                {
                    var py = y - targetLocation.MinY;
                    var rowOff = py * w;
                    var row = image.GetRowSpan(y);
                    for (var px = 0; px < w; px++)
                    {
                        var ix = targetLocation.Left + px;
                        ref var p = ref row[ix];
                        YCbCrColor.FromRgb(p, out var luma, out var cb, out var cr);
                        var sharpY = Math.Clamp(luma + (luma - blurPlane[rowOff + px]) * amount, 0f, 255f);
                        p = YCbCrColor.ToRgb(sharpY, cb, cr, p.A);
                    }
                }
            );
        }
        finally
        {
            FilterBufferPool.Return(yPlane);
            FilterBufferPool.Return(tmpPlane);
            FilterBufferPool.Return(blurPlane);
        }

        return image;
    }
}

/// <summary>
/// Simulates chroma subsampling (4:2:0, 4:2:2, or 4:1:1) by averaging Cb/Cr within chroma blocks while keeping luma full-res.
/// </summary>
public sealed class ChromaSubsample(ChromaSubsamplingMode mode = ChromaSubsamplingMode.Ratio420)
    : IFilter,
        IFilterInfo
{
    /// <summary>Subsampling ratio.</summary>
    public ChromaSubsamplingMode Mode { get; } = mode;

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var (bw, bh) = Mode switch
        {
            ChromaSubsamplingMode.Ratio422 => (2, 1),
            ChromaSubsamplingMode.Ratio411 => (4, 1),
            _ => (2, 2),
        };

        for (var by = targetLocation.MinY; by < targetLocation.MaxY; by += bh)
        {
            var yEnd = Math.Min(by + bh, targetLocation.MaxY);
            for (var bx = targetLocation.Left; bx < targetLocation.Right; bx += bw)
            {
                var xEnd = Math.Min(bx + bw, targetLocation.Right);
                float sumCb = 0f, sumCr = 0f;
                var count = 0;

                for (var y = by; y < yEnd; y++)
                {
                    var row = image.GetRowSpan(y);
                    for (var x = bx; x < xEnd; x++)
                    {
                        YCbCrColor.FromRgb(row[x], out _, out var cb, out var cr);
                        sumCb += cb;
                        sumCr += cr;
                        count++;
                    }
                }

                var avgCb = sumCb / count;
                var avgCr = sumCr / count;

                for (var y = by; y < yEnd; y++)
                {
                    var row = image.GetRowSpan(y);
                    for (var x = bx; x < xEnd; x++)
                    {
                        ref var p = ref row[x];
                        YCbCrColor.FromRgb(p, out var luma, out _, out _);
                        p = YCbCrColor.ToRgb(luma, avgCb, avgCr, p.A);
                    }
                }
            }
        }

        return image;
    }
}
