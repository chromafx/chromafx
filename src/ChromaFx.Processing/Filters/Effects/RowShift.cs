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
/// Shifts each row horizontally by a whole number of pixels: a sine wave plus optional random
/// jitter (VHS wobble / tracking tear / sync glitch). Pixels shifted in from outside the target
/// repeat the edge pixel, or wrap around when <see cref="Wrap"/> is set.
/// </summary>
/// <param name="amplitude">Peak sine shift in pixels. Default 4.</param>
/// <param name="period">Sine period in rows (≥ 1). Default 32.</param>
/// <param name="phase">Sine phase in radians. Default 0.</param>
/// <param name="jitter">Peak random per-row shift in pixels. Default 0 (none).</param>
/// <param name="seed">Optional seed for the jitter; when specified, output is deterministic.</param>
/// <param name="wrap">Wrap shifted pixels around the row instead of repeating the edge. Default false.</param>
public sealed class RowShift(
    float amplitude = 4f,
    float period = 32f,
    float phase = 0f,
    float jitter = 0f,
    int? seed = null,
    bool wrap = false
) : IFilter, IFilterInfo
{
    /// <summary>Gets the peak sine shift in pixels.</summary>
    public float Amplitude { get; } = amplitude;

    /// <summary>Gets the sine period in rows.</summary>
    public float Period { get; } = Math.Max(1f, period);

    /// <summary>Gets the sine phase in radians.</summary>
    public float Phase { get; } = phase;

    /// <summary>Gets the peak random per-row shift in pixels.</summary>
    public float Jitter { get; } = Math.Max(0f, jitter);

    /// <summary>Gets the optional jitter seed.</summary>
    public int? Seed { get; } = seed;

    /// <summary>Gets whether shifted pixels wrap around the row.</summary>
    public bool Wrap { get; } = wrap;

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => Jitter <= 0f || Seed.HasValue;

    /// <inheritdoc />
    public bool UsesSeed => Jitter > 0f;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || (Amplitude == 0f && Jitter <= 0f))
            return image;

        targetLocation = targetLocation.Normalize(image);
        var width = targetLocation.Width;
        var left = targetLocation.Left;
        var baseSeed = NoiseHash.ResolveSeed(Seed);
        var omega = MathF.PI * 2f / Period;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var ry = y - targetLocation.MinY;
                var offset = Amplitude * MathF.Sin(ry * omega + Phase);
                if (Jitter > 0f)
                    offset += Jitter * NoiseHash.Signed(baseSeed, 0, ry, 0);
                var shift = (int)MathF.Round(offset);
                if (shift == 0)
                    return;

                var row = image.GetRowSpan(y).Slice(left, width);
                var copy = FilterBufferPool.RentCopy(row);
                try
                {
                    for (var x = 0; x < width; x++)
                    {
                        var sx = x - shift;
                        sx = Wrap ? ((sx % width) + width) % width : Math.Clamp(sx, 0, width - 1);
                        row[x] = copy[sx];
                    }
                }
                finally
                {
                    FilterBufferPool.Return(copy);
                }
            }
        );

        return image;
    }
}
