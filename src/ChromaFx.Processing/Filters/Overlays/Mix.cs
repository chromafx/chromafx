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
/// Applies an <see cref="IFilter"/> at a given strength (0–1) by blending the filtered result
/// back over the original image. Throws if the wrapped filter changes image dimensions.
/// </summary>
public sealed class Mix : IFilter, IFilterInfo
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Mix"/> class.
    /// </summary>
    /// <param name="filter">The filter to apply.</param>
    /// <param name="amount">Blend amount (0 = original, 1 = full filter).</param>
    public Mix(IFilter filter, float amount)
    {
        Filter = filter ?? throw new ArgumentNullException(nameof(filter));
        Amount = Math.Clamp(amount, 0f, 1f);
    }

    /// <summary>Gets the wrapped filter.</summary>
    public IFilter Filter { get; }

    /// <summary>Gets the blend amount (0–1).</summary>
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
                $"Mix cannot wrap size-changing filter '{Filter.GetType().Name}'."
            );

        if (Amount <= 0f || image.Width <= 0 || image.Height <= 0)
            return image;

        if (Amount >= 1f)
        {
            var origW = image.Width;
            var origH = image.Height;
            Filter.Apply(image, targetLocation);
            if (image.Width != origW || image.Height != origH)
                throw new InvalidOperationException(
                    $"Mix cannot wrap filter '{Filter.GetType().Name}' because it changed image dimensions from {origW}×{origH} to {image.Width}×{image.Height}."
                );
            return image;
        }

        targetLocation = targetLocation.Normalize(image);
        var filtered = image.Clone();
        Filter.Apply(filtered, targetLocation);
        if (filtered.Width != image.Width || filtered.Height != image.Height)
            throw new InvalidOperationException(
                $"Mix cannot wrap filter '{Filter.GetType().Name}' because it changed image dimensions from {image.Width}×{image.Height} to {filtered.Width}×{filtered.Height}."
            );

        var t = Amount;
        var inv = 1f - t;
        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var dst = image.GetRowSpan(y);
                var src = filtered.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    var a = dst[x];
                    var b = src[x];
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
