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
/// Impulse noise: replaces a random fraction of pixels with <see cref="Salt"/> or
/// <see cref="Pepper"/> (half each). Pixel alpha is preserved.
/// </summary>
/// <param name="amount">Fraction of pixels affected (0–1). Default 0.02.</param>
/// <param name="seed">Optional seed; when specified, output is deterministic.</param>
/// <param name="salt">Bright impulse color. <see langword="null"/> (default) uses white.</param>
/// <param name="pepper">Dark impulse color. <see langword="null"/> (default) uses black.</param>
public sealed class SaltAndPepper(
    float amount = 0.02f,
    int? seed = null,
    Color? salt = null,
    Color? pepper = null
) : IFilter, IFilterInfo
{
    /// <summary>Gets the fraction of pixels affected.</summary>
    public float Amount { get; } = Math.Clamp(amount, 0f, 1f);

    /// <summary>Gets the optional seed.</summary>
    public int? Seed { get; } = seed;

    /// <summary>Gets the bright impulse color.</summary>
    public Color Salt { get; } = salt ?? Color.White;

    /// <summary>Gets the dark impulse color.</summary>
    public Color Pepper { get; } = pepper ?? Color.Black;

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
        var amount = Amount;
        var half = amount * 0.5f;
        var salt = Salt;
        var pepper = Pepper;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    var u = NoiseHash.Uniform(baseSeed, x, y, 0);
                    if (u >= amount)
                        continue;

                    ref var p = ref row[x];
                    var c = u < half ? pepper : salt;
                    p = new Color(c.R, c.G, c.B, p.A);
                }
            }
        );

        return image;
    }
}
