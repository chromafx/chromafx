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
using ChromaFx.Core.Colors;
using ChromaFx.Processing;
using ChromaFx.Processing.Filters;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Retro.Filters;

/// <summary>
/// Stylized CRT monitor look: barrel bend, <see cref="Scanlines"/>, soft phosphor bloom,
/// RGB triad mask, and edge vignette. Not a CRT / NTSC model.
/// </summary>
/// <param name="strength">
/// Blend toward the CRT result (0–1). Default 1.
/// </param>
/// <param name="curvature">
/// Barrel bend amount (0–0.5). Default 0.06. Zero skips the warp.
/// </param>
/// <param name="mask">
/// RGB shadow-mask strength (0–1). Default 0.18. Zero skips the mask.
/// </param>
/// <param name="scanlineStrength">
/// Passed to <see cref="Scanlines"/>. Default 0.45.
/// </param>
/// <param name="scanlineSpacing">
/// Passed to <see cref="Scanlines"/>. Default 2.
/// </param>
/// <param name="border">
/// Fill for barrel samples outside the source. <see langword="null"/> (default) uses
/// opaque black. Pass a transparent color (e.g. <c>new Color(0, 0, 0, 0)</c>) to clear,
/// or any other color for a custom bezel.
/// </param>
public sealed class Crt(
    float strength = 1f,
    float curvature = 0.06f,
    float mask = 0.18f,
    float scanlineStrength = 0.45f,
    int scanlineSpacing = 2,
    Color? border = null
) : IFilter
{
    /// <summary>Gets the blend toward the CRT result (0–1).</summary>
    public float Strength { get; } = strength;

    /// <summary>Gets the barrel curvature amount.</summary>
    public float Curvature { get; } = curvature;

    /// <summary>Gets the RGB triad mask strength (0–1).</summary>
    public float Mask { get; } = mask;

    /// <summary>Gets the scanline dark-band strength.</summary>
    public float ScanlineStrength { get; } = scanlineStrength;

    /// <summary>Gets the scanline period in rows.</summary>
    public int ScanlineSpacing { get; } = scanlineSpacing;

    /// <summary>Gets the out-of-bounds barrel fill (opaque black when unspecified).</summary>
    public Color Border { get; } = border ?? Color.Black;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return image;

        var amount = Math.Clamp(Strength, 0f, 1f);
        if (amount <= 0f)
            return image;

        targetLocation = targetLocation.Normalize(image);

        if (amount < 1f)
        {
            using var original = new PixelSnapshot(image);
            ApplyStages(image, targetLocation);
            Parallel.For(
                targetLocation.MinY,
                targetLocation.MaxY,
                y =>
                {
                    var row = image.GetRowSpan(y);
                    for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                    {
                        var a = original[x, y];
                        var b = row[x];
                        row[x] = new Color(
                            (byte)(a.R + (b.R - a.R) * amount + 0.5f),
                            (byte)(a.G + (b.G - a.G) * amount + 0.5f),
                            (byte)(a.B + (b.B - a.B) * amount + 0.5f),
                            (byte)(a.A + (b.A - a.A) * amount + 0.5f)
                        );
                    }
                }
            );
        }
        else
        {
            ApplyStages(image, targetLocation);
        }

        return image;
    }

    private void ApplyStages(Image image, Rectangle targetLocation)
    {
        ApplyBarrel(image, targetLocation, Math.Clamp(Curvature, 0f, 0.5f), Border);
        new Scanlines(ScanlineStrength, ScanlineSpacing).Apply(image, targetLocation);
        ApplyBloom(image, targetLocation);
        ApplyMask(image, targetLocation, Math.Clamp(Mask, 0f, 1f));
        ApplyVignette(image, targetLocation);
    }

    private static void ApplyBarrel(Image image, Rectangle target, float curvature, Color border)
    {
        if (curvature <= 1e-4f)
            return;

        using var source = new PixelSnapshot(image);
        var w = image.Width;
        var h = image.Height;
        var cx = (w - 1) * 0.5f;
        var cy = (h - 1) * 0.5f;
        var halfW = Math.Max(1f, cx);
        var halfH = Math.Max(1f, cy);
        var maxX = w - 1;
        var maxY = h - 1;

        Parallel.For(
            target.MinY,
            target.MaxY,
            y =>
            {
                var row = image.GetRowSpan(y);
                var ny = (y - cy) / halfH;
                for (var x = target.Left; x < target.Right; x++)
                {
                    var nx = (x - cx) / halfW;
                    var r2 = nx * nx + ny * ny;
                    // Zero-mean barrel: mid-edges stay framed (scale≈1). Center
                    // magnifies slightly; corners ease out. Avoids a global zoom-crop.
                    var scale = 1f + curvature * (r2 - 1f);
                    scale = Math.Clamp(scale, 0.55f, 1.75f);
                    var sx = cx + (x - cx) * scale;
                    var sy = cy + (y - cy) * scale;
                    row[x] =
                        sx < 0f || sy < 0f || sx > maxX || sy > maxY
                            ? border
                            : source.SampleBilinear(sx, sy);
                }
            }
        );
    }

    private static void ApplyBloom(Image image, Rectangle target)
    {
        var w = image.Width;
        var h = image.Height;
        var pixels = w * h;
        var energy = FilterBufferPool.RentFloat(pixels);
        var soft = FilterBufferPool.RentFloat(pixels);

        try
        {
            Array.Clear(energy, 0, pixels);
            const float thresh = 0.72f;
            const float bloomAmt = 0.45f;
            const int radius = 3;

            for (var y = 0; y < h; y++)
            {
                var row = image.GetRowSpan(y);
                for (var x = 0; x < w; x++)
                {
                    var p = row[x];
                    var luma = (0.299f * p.R + 0.587f * p.G + 0.114f * p.B) / 255f;
                    var excess = luma - thresh;
                    if (excess > 0f)
                        energy[y * w + x] = excess / Math.Max(1e-6f, 1f - thresh);
                }
            }

            // Separable box blur → soft phosphor glow.
            Array.Clear(soft, 0, pixels);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    float sum = 0f;
                    var count = 0;
                    var x0 = Math.Max(0, x - radius);
                    var x1 = Math.Min(w - 1, x + radius);
                    for (var i = x0; i <= x1; i++)
                    {
                        sum += energy[y * w + i];
                        count++;
                    }

                    soft[y * w + x] = sum / count;
                }
            }

            Array.Clear(energy, 0, pixels);
            for (var y = 0; y < h; y++)
            {
                var y0 = Math.Max(0, y - radius);
                var y1 = Math.Min(h - 1, y + radius);
                for (var x = 0; x < w; x++)
                {
                    float sum = 0f;
                    var count = 0;
                    for (var j = y0; j <= y1; j++)
                    {
                        sum += soft[j * w + x];
                        count++;
                    }

                    energy[y * w + x] = sum / count;
                }
            }

            Parallel.For(
                target.MinY,
                target.MaxY,
                y =>
                {
                    var row = image.GetRowSpan(y);
                    for (var x = target.Left; x < target.Right; x++)
                    {
                        var glow = energy[y * w + x] * bloomAmt * 255f;
                        if (glow <= 0f)
                            continue;

                        ref var p = ref row[x];
                        p = new Color(
                            Clamp(p.R + glow),
                            Clamp(p.G + glow * 0.95f),
                            Clamp(p.B + glow * 0.88f),
                            p.A
                        );
                    }
                }
            );
        }
        finally
        {
            FilterBufferPool.Return(soft);
            FilterBufferPool.Return(energy);
        }
    }

    private static void ApplyMask(Image image, Rectangle target, float mask)
    {
        if (mask <= 1e-4f)
            return;

        Parallel.For(
            target.MinY,
            target.MaxY,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = target.Left; x < target.Right; x++)
                {
                    ref var p = ref row[x];
                    // Cosine RGB triad around 1 — reads as a mask without black gaps.
                    var t = (x % 3) * (MathF.PI * 2f / 3f);
                    var amp = mask * 0.28f;
                    var r = p.R * (1f + amp * MathF.Cos(t));
                    var g = p.G * (1f + amp * MathF.Cos(t + 2.0943952f));
                    var b = p.B * (1f + amp * MathF.Cos(t + 4.1887903f));
                    p = new Color(Clamp(r), Clamp(g), Clamp(b), p.A);
                }
            }
        );
    }

    private static void ApplyVignette(Image image, Rectangle target)
    {
        var w = image.Width;
        var h = image.Height;
        var cx = (w - 1) * 0.5f;
        var cy = (h - 1) * 0.5f;
        var invCorner = 1f / MathF.Sqrt(cx * cx + cy * cy + 1e-6f);
        const float vigAmt = 0.18f;

        Parallel.For(
            target.MinY,
            target.MaxY,
            y =>
            {
                var row = image.GetRowSpan(y);
                var dy = y - cy;
                for (var x = target.Left; x < target.Right; x++)
                {
                    var dx = x - cx;
                    var radial = MathF.Sqrt(dx * dx + dy * dy) * invCorner;
                    var dark = radial * radial * vigAmt;
                    if (dark <= 1e-4f)
                        continue;

                    var mul = 1f - Math.Clamp(dark, 0f, 0.85f);
                    ref var p = ref row[x];
                    p = new Color(
                        (byte)(p.R * mul + 0.5f),
                        (byte)(p.G * mul + 0.5f),
                        (byte)(p.B * mul + 0.5f),
                        p.A
                    );
                }
            }
        );
    }

    private static byte Clamp(float v) => (byte)Math.Clamp(v + 0.5f, 0f, 255f);
}
