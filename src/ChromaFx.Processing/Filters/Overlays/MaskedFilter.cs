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

namespace ChromaFx.Processing.Filters.Overlays;

/// <summary>
/// Applies an <see cref="IFilter"/> through a <see cref="Mask"/>: the filter runs on a full copy of
/// the image (so blurs and other neighborhood filters sample unmasked pixels and leave no seams), then
/// each pixel is blended back by its mask weight × <see cref="Amount"/>. Mask weights are evaluated
/// on the unfiltered input. Throws if the wrapped filter changes image dimensions.
/// </summary>
public sealed class MaskedFilter : IFilter, IFilterInfo
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MaskedFilter"/> class.
    /// </summary>
    /// <param name="filter">The filter to apply.</param>
    /// <param name="mask">Where to apply it (weight 1 = full filter, 0 = original).</param>
    /// <param name="amount">Global strength multiplier (0–1). Default 1.</param>
    public MaskedFilter(IFilter filter, Mask mask, float amount = 1f)
    {
        Filter = filter ?? throw new ArgumentNullException(nameof(filter));
        Mask = mask ?? throw new ArgumentNullException(nameof(mask));
        Amount = Math.Clamp(amount, 0f, 1f);
    }

    /// <summary>Gets the wrapped filter.</summary>
    public IFilter Filter { get; }

    /// <summary>Gets the mask.</summary>
    public Mask Mask { get; }

    /// <summary>Gets the global strength (0–1).</summary>
    public float Amount { get; }

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => Filter is not IFilterInfo info || info.IsDeterministic;

    /// <inheritdoc />
    public bool UsesSeed => Filter is IFilterInfo info && info.UsesSeed;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (Filter is IFilterInfo { ChangesSize: true })
            throw new InvalidOperationException(
                $"MaskedFilter cannot wrap size-changing filter '{Filter.GetType().Name}'."
            );

        if (Amount <= 0f || image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var filtered = image.Clone();
        Filter.Apply(filtered, targetLocation);
        if (filtered.Width != image.Width || filtered.Height != image.Height)
            throw new InvalidOperationException(
                $"MaskedFilter cannot wrap filter '{Filter.GetType().Name}' because it changed image dimensions from {image.Width}×{image.Height} to {filtered.Width}×{filtered.Height}."
            );

        var amount = Amount;
        var left = targetLocation.Left;
        var right = targetLocation.Right;
        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var weights = new float[right - left];
                Mask.FillRow(image, y, left, right, weights);
                var dst = image.GetRowSpan(y);
                var src = filtered.GetRowSpan(y);
                for (var x = left; x < right; x++)
                {
                    var t = weights[x - left] * amount;
                    if (t <= 0f)
                        continue;
                    var a = dst[x];
                    var b = src[x];
                    if (t >= 1f)
                    {
                        dst[x] = b;
                        continue;
                    }

                    var inv = 1f - t;
                    dst[x] = new Color(
                        (byte)(a.R * inv + b.R * t + 0.5f),
                        (byte)(a.G * inv + b.G * t + 0.5f),
                        (byte)(a.B * inv + b.B * t + 0.5f),
                        (byte)(a.A * inv + b.A * t + 0.5f)
                    );
                }
            }
        );

        return image;
    }
}
