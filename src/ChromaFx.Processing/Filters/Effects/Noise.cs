/*
 * Copyright 2017–2020 JaCraig
 * Modifications Copyright 2023–2025 Ho Tzin Mein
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
using ChromaFx.Processing.Numerics;
using Random = ChromaFx.Processing.Numerics.Random;

namespace ChromaFx.Processing.Filters.Effects;

/// <summary>
/// Adds randomization to an image
/// </summary>
/// <seealso cref="IFilter"/>
/// <remarks>
/// Initializes a new instance of the <see cref="Noise"/> class.
/// </remarks>
/// <param name="amount">The amount of potential randomization (0 to 1).</param>
/// <param name="seed">Optional seed; when specified, output is deterministic.</param>
public class Noise(byte amount, int? seed = null) : IFilter, IFilterInfo
{
    /// <summary>
    /// Gets or sets the amount.
    /// </summary>
    /// <value>The amount.</value>
    public byte Amount { get; set; } = amount;

    /// <summary>
    /// Gets the optional seed for deterministic output.
    /// </summary>
    public int? Seed { get; } = seed;

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => Seed.HasValue;

    /// <inheritdoc />
    public bool UsesSeed => true;

    /// <summary>
    /// Applies the filter to the specified image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="targetLocation">The target location.</param>
    /// <returns>The image</returns>
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        var seed = Seed;

        Parallel.For(
            targetLocation.MinY,
            targetLocation.MaxY,
            y =>
            {
                var row = image.GetRowSpan(y);
                var rng = seed.HasValue ? new System.Random(unchecked(seed.Value * 397 ^ y)) : null;
                for (var x = targetLocation.Left; x < targetLocation.Right; ++x)
                {
                    ref var pixel = ref row[x];
                    var dr = rng is not null
                        ? rng.Next(-Amount, Amount)
                        : Random.ThreadSafeNext(-Amount, Amount);
                    var dg = rng is not null
                        ? rng.Next(-Amount, Amount)
                        : Random.ThreadSafeNext(-Amount, Amount);
                    var db = rng is not null
                        ? rng.Next(-Amount, Amount)
                        : Random.ThreadSafeNext(-Amount, Amount);
                    var r = pixel.R + dr;
                    var g = pixel.G + dg;
                    var b = pixel.B + db;

                    pixel.R = r.ToByte();
                    pixel.G = g.ToByte();
                    pixel.B = b.ToByte();
                }
            }
        );

        return image;
    }
}
