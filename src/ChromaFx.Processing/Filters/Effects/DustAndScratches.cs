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
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Effects;

/// <summary>
/// Film dust, hairs, and vertical scratches. Positions are normalized and sizes scale with the
/// image short side, so a given seed produces the same layout at any resolution (preview and
/// full-size renders match). Pixel alpha is preserved.
/// </summary>
/// <param name="dust">Dust and hair density (0–1; 1 ≈ 80 particles). Default 0.5.</param>
/// <param name="scratches">Scratch density (0–1; 1 ≈ 8 scratches). Default 0.3.</param>
/// <param name="seed">Optional seed; when specified, output is deterministic.</param>
/// <param name="dustColor">Dust and hair color. Default near-black (print dust).</param>
/// <param name="scratchColor">Scratch color. Default warm off-white (emulsion scratch).</param>
public sealed class DustAndScratches(
    float dust = 0.5f,
    float scratches = 0.3f,
    int? seed = null,
    Color? dustColor = null,
    Color? scratchColor = null
) : IFilter, IFilterInfo
{
    private const int MaxDust = 80;
    private const int MaxScratches = 8;

    /// <summary>Gets the dust density (0–1).</summary>
    public float Dust { get; } = Math.Clamp(dust, 0f, 1f);

    /// <summary>Gets the scratch density (0–1).</summary>
    public float Scratches { get; } = Math.Clamp(scratches, 0f, 1f);

    /// <summary>Gets the optional seed.</summary>
    public int? Seed { get; } = seed;

    /// <summary>Gets the dust color.</summary>
    public Color DustColor { get; } = dustColor ?? new Color(22, 20, 18, 255);

    /// <summary>Gets the scratch color.</summary>
    public Color ScratchColor { get; } = scratchColor ?? new Color(236, 230, 214, 255);

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => Seed.HasValue;

    /// <inheritdoc />
    public bool UsesSeed => true;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || (Dust <= 0f && Scratches <= 0f))
            return image;

        targetLocation = targetLocation.Normalize(image);
        var seedValue = NoiseHash.ResolveSeed(Seed);
        var shortSide = (float)Math.Min(image.Width, image.Height);

        var dustCount = (int)MathF.Round(Dust * MaxDust);
        for (var i = 0; i < dustCount; i++)
        {
            float U(uint k) => NoiseHash.Uniform(seedValue, i, 0, k);
            var cx = U(0) * image.Width;
            var cy = U(1) * image.Height;
            var opacity = 0.45f + 0.5f * U(4);
            if (U(2) < 0.25f)
            {
                DrawHair(image, targetLocation, cx, cy, shortSide, opacity, U(3), U(5), U(6));
                continue;
            }

            var size = U(3);
            var radius = shortSide * (0.0012f + 0.004f * size * size);
            DrawDisc(image, targetLocation, cx, cy, radius, DustColor, opacity);
            var angle = U(5) * MathF.Tau;
            DrawDisc(
                image,
                targetLocation,
                cx + MathF.Cos(angle) * radius * 0.8f,
                cy + MathF.Sin(angle) * radius * 0.8f,
                radius * 0.6f * U(6),
                DustColor,
                opacity
            );
        }

        var scratchCount = (int)MathF.Round(Scratches * MaxScratches);
        for (var i = 0; i < scratchCount; i++)
        {
            float U(uint k) => NoiseHash.Uniform(seedValue, i, 1, k);
            DrawScratch(image, targetLocation, seedValue, i, shortSide, U(0), U(1), U(2), U(3), U(4), U(5));
        }

        return image;
    }

    private void DrawHair(
        Image image,
        Rectangle clip,
        float startX,
        float startY,
        float shortSide,
        float opacity,
        float lengthRand,
        float angleRand,
        float bendRand
    )
    {
        var length = shortSide * (0.015f + 0.04f * lengthRand);
        var angle = angleRand * MathF.Tau;
        var bend = (bendRand - 0.5f) * 3f;
        var radius = Math.Max(0.35f, shortSide * 0.00045f);
        var steps = Math.Max(2, (int)MathF.Ceiling(length / 0.5f));
        var x = startX;
        var y = startY;
        var step = length / steps;
        for (var s = 0; s <= steps; s++)
        {
            DrawDisc(image, clip, x, y, radius, DustColor, opacity);
            var a = angle + bend * s / steps;
            x += MathF.Cos(a) * step;
            y += MathF.Sin(a) * step;
        }
    }

    private void DrawScratch(
        Image image,
        Rectangle clip,
        uint seedValue,
        int index,
        float shortSide,
        float xRand,
        float startRand,
        float lengthRand,
        float wobbleRand,
        float opacityRand,
        float phaseRand
    )
    {
        var h = image.Height;
        var length = (0.3f + 0.7f * lengthRand) * h;
        var y0 = startRand * (h - length);
        var y1 = y0 + length;
        var baseX = xRand * image.Width;
        var amplitude = shortSide * 0.003f * wobbleRand;
        var phase = phaseRand * MathF.Tau;
        var halfWidth = Math.Max(0.3f, shortSide * 0.0004f);
        var opacity = 0.25f + 0.45f * opacityRand;
        var fade = Math.Max(1f, length * 0.05f);

        var yStart = Math.Max(clip.MinY, (int)MathF.Floor(y0));
        var yEnd = Math.Min(clip.MaxY, (int)MathF.Ceiling(y1));
        for (var y = yStart; y < yEnd; y++)
        {
            var t = (y + 0.5f) / h;
            var xc = baseX + amplitude * MathF.Sin(t * 5f * MathF.Tau + phase);
            var ends = RadialFalloff.SmoothStep(0f, fade, y - y0) * RadialFalloff.SmoothStep(0f, fade, y1 - y);
            var breaks = RadialFalloff.SmoothStep(0.3f, 0.45f, ValueNoise.Sample(seedValue, t * 24f, index * 7.3f, 11));
            var alpha = opacity * ends * breaks;
            if (alpha <= 0f)
                continue;

            var row = image.GetRowSpan(y);
            var xStart = Math.Max(clip.Left, (int)MathF.Floor(xc - halfWidth));
            var xEnd = Math.Min(clip.Right, (int)MathF.Ceiling(xc + halfWidth));
            for (var x = xStart; x < xEnd; x++)
            {
                var cover = Math.Min(x + 1f, xc + halfWidth) - Math.Max(x, xc - halfWidth);
                if (cover > 0f)
                    row[x] = Blend(row[x], ScratchColor, Math.Min(1f, cover) * alpha);
            }
        }
    }

    private static void DrawDisc(Image image, Rectangle clip, float cx, float cy, float radius, Color color, float opacity)
    {
        if (radius <= 0f)
            return;
        var xStart = Math.Max(clip.Left, (int)MathF.Floor(cx - radius - 1f));
        var xEnd = Math.Min(clip.Right, (int)MathF.Ceiling(cx + radius + 1f));
        var yStart = Math.Max(clip.MinY, (int)MathF.Floor(cy - radius - 1f));
        var yEnd = Math.Min(clip.MaxY, (int)MathF.Ceiling(cy + radius + 1f));
        for (var y = yStart; y < yEnd; y++)
        {
            var row = image.GetRowSpan(y);
            var dy = y + 0.5f - cy;
            for (var x = xStart; x < xEnd; x++)
            {
                var dx = x + 0.5f - cx;
                var cover = Math.Clamp(radius + 0.5f - MathF.Sqrt(dx * dx + dy * dy), 0f, 1f);
                if (radius < 0.5f)
                    cover *= radius * 2f;
                if (cover > 0f)
                    row[x] = Blend(row[x], color, cover * opacity);
            }
        }
    }

    private static Color Blend(Color dst, Color ink, float t)
    {
        var inv = 1f - t;
        return new Color(
            (byte)(dst.R * inv + ink.R * t + 0.5f),
            (byte)(dst.G * inv + ink.G * t + 0.5f),
            (byte)(dst.B * inv + ink.B * t + 0.5f),
            dst.A
        );
    }
}
