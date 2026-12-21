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

#nullable enable

using ChromaFx.Core;
using ChromaFx.Processing.Numerics;
using ChromaFx.Processing.Simd;

namespace ChromaFx.Processing.Filters.Normalization;

/// <summary>
/// Photographic exposure in stops: scales linear light by <c>2^stops</c> (sRGB decode → multiply →
/// encode). Values above white clip hard unless <see cref="SoftClipKnee"/> is set, in which case
/// highlights roll off smoothly (same curve as <see cref="SoftClip"/>, applied in linear light).
/// Alpha is preserved.
/// </summary>
public sealed class Exposure : IFilter, IFilterInfo
{
    private readonly byte[] _lut = new byte[256];

    /// <summary>
    /// Creates an exposure adjustment.
    /// </summary>
    /// <param name="stops">Exposure change in stops (−8…8). Positive brightens.</param>
    /// <param name="softClipKnee">
    /// Optional highlight roll-off knee in linear light (0–0.99). <see langword="null"/> (default) clips hard.
    /// </param>
    public Exposure(float stops, float? softClipKnee = null)
    {
        Stops = Math.Clamp(stops, -8f, 8f);
        SoftClipKnee = softClipKnee is { } k ? Math.Clamp(k, 0f, 0.99f) : null;

        var gain = MathF.Pow(2f, Stops);
        for (var i = 0; i < 256; i++)
        {
            var lin = Srgb.ToLinear(i / 255f) * gain;
            if (SoftClipKnee is { } knee)
                lin = SoftClip.Shoulder(lin, knee);
            _lut[i] = (byte)Math.Clamp((int)(Srgb.FromLinear(Math.Clamp(lin, 0f, 1f)) * 255f + 0.5f), 0, 255);
        }
    }

    /// <summary>Gets the exposure change in stops.</summary>
    public float Stops { get; }

    /// <summary>Gets the optional linear-light highlight roll-off knee.</summary>
    public float? SoftClipKnee { get; }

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
        var left = targetLocation.Left;
        var rowWidth = targetLocation.Right - left;
        var lut = _lut;
        FilterParallelism.ForRows(
            targetLocation,
            y => PixelSimd.ApplyRgbLut(image.GetRowSpan(y).Slice(left, rowWidth), lut)
        );
        return image;
    }
}
