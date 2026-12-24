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
/// Multiplies the image by a procedural paper stock: soft cloudy mottle plus fine tooth, tinted
/// toward an off-white. Texture coordinates are normalized to the short side, so the paper looks the
/// same at any resolution. Pixel alpha is preserved.
/// </summary>
/// <param name="amount">Blend toward the paper-multiplied result (0–1). Default 0.35.</param>
/// <param name="scale">Texture scale (0.25–4; larger = coarser mottle). Default 1.</param>
/// <param name="tint">Paper color. Default warm off-white.</param>
/// <param name="seed">Optional seed; when specified, output is deterministic.</param>
public sealed class PaperTexture(float amount = 0.35f, float scale = 1f, Color? tint = null, int? seed = null)
    : IFilter,
        IFilterInfo
{
    /// <summary>Gets the blend amount (0–1).</summary>
    public float Amount { get; } = Math.Clamp(amount, 0f, 1f);

    /// <summary>Gets the texture scale (0.25–4).</summary>
    public float Scale { get; } = Math.Clamp(scale, 0.25f, 4f);

    /// <summary>Gets the paper tint.</summary>
    public Color Tint { get; } = tint ?? new Color(246, 240, 226, 255);

    /// <summary>Gets the optional seed.</summary>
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
        if (image.Width <= 0 || image.Height <= 0 || Amount <= 0f)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var seedValue = NoiseHash.ResolveSeed(Seed);
        var frequency = 6f / Scale * RadialFalloff.InverseShortSide(image.Width, image.Height);
        var amountValue = Amount;
        var tr = Tint.R / 255f;
        var tg = Tint.G / 255f;
        var tb = Tint.B / 255f;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                var v = (y + 0.5f) * frequency;
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    var u = (x + 0.5f) * frequency;
                    var mottle = ValueNoise.Fractal(seedValue, u, v, 4);
                    var tooth = ValueNoise.Sample(seedValue, u * 14f, v * 14f, 97);
                    var fiber = ValueNoise.Sample(seedValue, u * 3f, v * 22f, 131);
                    var paper = 0.8f + 0.12f * mottle + 0.05f * tooth + 0.03f * fiber;
                    var keep = 1f - amountValue;
                    var multiply = amountValue * paper;

                    var c = row[x];
                    row[x] = new Color(
                        (byte)Math.Min(255f, c.R * (keep + multiply * tr) + 0.5f),
                        (byte)Math.Min(255f, c.G * (keep + multiply * tg) + 0.5f),
                        (byte)Math.Min(255f, c.B * (keep + multiply * tb) + 0.5f),
                        c.A
                    );
                }
            }
        );

        return image;
    }
}
