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
using ChromaFx.Processing.Numerics;
using ChromaFx.Processing.Simd;

namespace ChromaFx.Processing.Filters.Normalization;

/// <summary>
/// Highlight shoulder: channel values below <see cref="Knee"/> are unchanged; values above it are
/// compressed with a tanh roll-off, so white maps to about <c>knee + 0.76 × (1 − knee)</c>.
/// Softens blown highlights and harsh clipping. Alpha is preserved.
/// </summary>
/// <param name="knee">Start of the roll-off (0–0.99). Default 0.75.</param>
public sealed class SoftClip(float knee = 0.75f) : IFilter, IFilterInfo
{
    /// <summary>Gets the roll-off knee (0–0.99).</summary>
    public float Knee { get; } = Math.Clamp(knee, 0f, 0.99f);

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        var lut = new byte[256];
        for (var i = 0; i < 256; i++)
            lut[i] = (byte)Math.Clamp((int)(Shoulder(i / 255f, Knee) * 255f + 0.5f), 0, 255);

        var left = targetLocation.Left;
        var rowWidth = targetLocation.Right - left;
        FilterParallelism.ForRows(
            targetLocation,
            y => PixelSimd.ApplyRgbLut(image.GetRowSpan(y).Slice(left, rowWidth), lut)
        );
        return image;
    }

    internal static float Shoulder(float v, float knee)
    {
        if (v <= knee)
            return v;
        var range = 1f - knee;
        return knee + range * MathF.Tanh((v - knee) / range);
    }
}
