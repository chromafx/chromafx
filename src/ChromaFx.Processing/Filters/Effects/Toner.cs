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
/// Photocopy / laser-toner look: a soft luma threshold into ink and paper colors, with uneven toner
/// density, stray toner specks in light areas, and dropouts in solid blacks. Noise coordinates are
/// normalized to the short side, so specks scale with the image. Pixel alpha is preserved.
/// </summary>
/// <param name="threshold">Luma (0–1) at which ink gives way to paper. Default 0.5.</param>
/// <param name="softness">Half-width of the threshold transition (0–0.5). Default 0.08.</param>
/// <param name="speckle">Speck and dropout density (0–1). Default 0.3.</param>
/// <param name="ink">Toner color. Default near-black.</param>
/// <param name="paper">Paper color. Default off-white.</param>
/// <param name="seed">Optional seed; when specified, output is deterministic.</param>
public sealed class Toner(
    float threshold = 0.5f,
    float softness = 0.08f,
    float speckle = 0.3f,
    Color? ink = null,
    Color? paper = null,
    int? seed = null
) : IFilter, IFilterInfo
{
    /// <summary>Gets the threshold (0–1).</summary>
    public float Threshold { get; } = Math.Clamp(threshold, 0f, 1f);

    /// <summary>Gets the transition half-width (0–0.5).</summary>
    public float Softness { get; } = Math.Clamp(softness, 0f, 0.5f);

    /// <summary>Gets the speck density (0–1).</summary>
    public float Speckle { get; } = Math.Clamp(speckle, 0f, 1f);

    /// <summary>Gets the toner color.</summary>
    public Color Ink { get; } = ink ?? new Color(24, 22, 20, 255);

    /// <summary>Gets the paper color.</summary>
    public Color Paper { get; } = paper ?? new Color(238, 235, 226, 255);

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
        if (image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var seedValue = NoiseHash.ResolveSeed(Seed);
        var inv = RadialFalloff.InverseShortSide(image.Width, image.Height);
        var thresholdValue = Threshold;
        var soft = Math.Max(1e-3f, Softness);
        var speckEdge = 1f - Speckle * 0.06f;
        var dropEdge = 1f - Speckle * 0.04f;
        var useSpeckle = Speckle > 0f;
        var inkColor = Ink;
        var paperColor = Paper;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                var v = (y + 0.5f) * inv;
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    var u = (x + 0.5f) * inv;
                    var c = row[x];
                    var luma = (0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B) / 255f;
                    var mottle = (ValueNoise.Fractal(seedValue, u * 8f, v * 8f, 3) - 0.5f) * 0.12f;
                    var t = RadialFalloff.SmoothStep(
                        thresholdValue - soft + mottle,
                        thresholdValue + soft + mottle,
                        luma
                    );

                    if (useSpeckle)
                    {
                        var speck = ValueNoise.Sample(seedValue, u * 160f, v * 160f, 3);
                        t *= 1f - RadialFalloff.SmoothStep(speckEdge, speckEdge + 0.01f, speck);
                        var drop = ValueNoise.Sample(seedValue, u * 120f, v * 120f, 4);
                        t += (1f - t) * RadialFalloff.SmoothStep(dropEdge, dropEdge + 0.01f, drop);
                    }

                    var s = 1f - t;
                    row[x] = new Color(
                        (byte)(inkColor.R * s + paperColor.R * t + 0.5f),
                        (byte)(inkColor.G * s + paperColor.G * t + 0.5f),
                        (byte)(inkColor.B * s + paperColor.B * t + 0.5f),
                        c.A
                    );
                }
            }
        );

        return image;
    }
}
