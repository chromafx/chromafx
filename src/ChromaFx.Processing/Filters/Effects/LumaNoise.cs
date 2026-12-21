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
/// Luma-weighted Gaussian noise (sensor-style): noise strength is interpolated from
/// <see cref="Shadows"/> at black to <see cref="Highlights"/> at white, so dark areas can be
/// grainier than bright ones. Pixel alpha is preserved.
/// </summary>
/// <param name="amount">Noise standard deviation as a fraction of full range (0–1). Default 0.06.</param>
/// <param name="shadows">Strength multiplier at black (≥ 0). Default 1.</param>
/// <param name="highlights">Strength multiplier at white (≥ 0). Default 0.3.</param>
/// <param name="monochrome">Same noise on R, G, B (luma grain) instead of per-channel color noise. Default true.</param>
/// <param name="seed">Optional seed; when specified, output is deterministic.</param>
public sealed class LumaNoise(
    float amount = 0.06f,
    float shadows = 1f,
    float highlights = 0.3f,
    bool monochrome = true,
    int? seed = null
) : IFilter, IFilterInfo
{
    /// <summary>Gets the noise standard deviation (0–1 of full range).</summary>
    public float Amount { get; } = Math.Clamp(amount, 0f, 1f);

    /// <summary>Gets the strength multiplier at black.</summary>
    public float Shadows { get; } = Math.Max(0f, shadows);

    /// <summary>Gets the strength multiplier at white.</summary>
    public float Highlights { get; } = Math.Max(0f, highlights);

    /// <summary>Gets whether the noise is monochrome.</summary>
    public bool Monochrome { get; } = monochrome;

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
        var baseSeed = NoiseHash.ResolveSeed(Seed);
        var sigma = Amount * 255f;
        var shadows = Shadows;
        var highlights = Highlights;
        var mono = Monochrome;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    ref var p = ref row[x];
                    var luma = (p.R * 54 + p.G * 183 + p.B * 19) / (255f * 256f);
                    var scale = sigma * (shadows + (highlights - shadows) * luma);
                    if (scale <= 0f)
                        continue;

                    float nr, ng, nb;
                    if (mono)
                    {
                        nr = ng = nb = NoiseHash.Gaussian(baseSeed, x, y, 0) * scale;
                    }
                    else
                    {
                        nr = NoiseHash.Gaussian(baseSeed, x, y, 0) * scale;
                        ng = NoiseHash.Gaussian(baseSeed, x, y, 1) * scale;
                        nb = NoiseHash.Gaussian(baseSeed, x, y, 2) * scale;
                    }

                    p = new Color(Clamp(p.R + nr), Clamp(p.G + ng), Clamp(p.B + nb), p.A);
                }
            }
        );

        return image;
    }

    private static byte Clamp(float v) => (byte)Math.Clamp((int)(v + 0.5f), 0, 255);
}
