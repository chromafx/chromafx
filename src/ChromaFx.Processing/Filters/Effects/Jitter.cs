/*
 * Copyright 2017–2020 JaCraig
 * Modifications Copyright 2023–2026 Ho Tzin Mein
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

namespace ChromaFx.Processing.Filters.Effects;

/// <summary>
/// Adds randomization to each pixel in an image
/// </summary>
/// <seealso cref="IFilter"/>
/// <remarks>
/// Initializes a new instance of the <see cref="Jitter"/> class.
/// </remarks>
/// <param name="amount">The amount of potential randomization.</param>
/// <param name="seed">Optional seed; when specified, output is deterministic.</param>
public class Jitter(int amount, int? seed = null) : IFilter, IFilterInfo
{
    /// <summary>
    /// Gets or sets the amount.
    /// </summary>
    /// <value>The amount.</value>
    public int Amount { get; set; } = amount;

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
        if (Amount == 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var source = FilterBufferPool.RentTightCopy(image);
        var seed = Seed;
        try
        {
            Parallel.For(
                targetLocation.MinY,
                targetLocation.MaxY,
                y =>
                {
                    var destRow = image.GetRowSpan(y);
                    var rng = seed.HasValue ? new System.Random(unchecked(seed.Value * 397 ^ y)) : null;
                    for (var x = targetLocation.Left; x < targetLocation.Right; ++x)
                    {
                        var dx = rng is not null
                            ? rng.Next(-Amount, Amount)
                            : Numerics.Random.ThreadSafeNext(-Amount, Amount);
                        var dy = rng is not null
                            ? rng.Next(-Amount, Amount)
                            : Numerics.Random.ThreadSafeNext(-Amount, Amount);
                        var newX = dx + x;
                        var newY = dy + y;
                        newX =
                            newX < targetLocation.Left ? targetLocation.Left
                            : newX >= targetLocation.Right ? targetLocation.Right - 1
                            : newX;
                        newY =
                            newY < targetLocation.MinY ? targetLocation.MinY
                            : newY >= targetLocation.MaxY ? targetLocation.MaxY - 1
                            : newY;

                        destRow[x] = source[newY * image.Width + newX];
                    }
                }
            );
        }
        finally
        {
            FilterBufferPool.Return(source);
        }

        return image;
    }
}
