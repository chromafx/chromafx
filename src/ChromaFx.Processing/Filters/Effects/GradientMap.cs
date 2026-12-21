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
/// Maps each pixel's BT.709 luma through a <see cref="ColorGradient"/> (shadows → position 0,
/// highlights → position 1). Gradient alpha is ignored; pixel alpha is preserved.
/// </summary>
/// <param name="gradient">Gradient to map luma onto.</param>
/// <param name="amount">Blend toward the mapped color (0–1). Default 1.</param>
public sealed class GradientMap(ColorGradient gradient, float amount = 1f) : IFilter, IFilterInfo
{
    /// <summary>Gets the gradient.</summary>
    public ColorGradient Gradient { get; } = gradient ?? throw new ArgumentNullException(nameof(gradient));

    /// <summary>Gets the blend amount (0–1).</summary>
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
        if (image.Width <= 0 || image.Height <= 0 || Amount <= 0f)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var lut = Gradient.BuildLut();
        var amount = Amount;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    ref var p = ref row[x];
                    var luma = (p.R * 54 + p.G * 183 + p.B * 19 + 128) >> 8;
                    var m = lut[Math.Min(255, luma)];
                    p =
                        amount >= 1f
                            ? new Color(m.R, m.G, m.B, p.A)
                            : new Color(
                                (byte)(p.R + (m.R - p.R) * amount + 0.5f),
                                (byte)(p.G + (m.G - p.G) * amount + 0.5f),
                                (byte)(p.B + (m.B - p.B) * amount + 0.5f),
                                p.A
                            );
                }
            }
        );

        return image;
    }
}
