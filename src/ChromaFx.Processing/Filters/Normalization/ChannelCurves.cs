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
/// Per-channel tone curves (piecewise-linear control points in 0–1, same rules as <see cref="Curves"/>).
/// The optional master curve is applied first, then each channel's own curve. A <see langword="null"/>
/// curve is identity. Alpha is preserved.
/// </summary>
public sealed class ChannelCurves : IFilter, IFilterInfo
{
    private readonly byte[] _lutR = new byte[256];
    private readonly byte[] _lutG = new byte[256];
    private readonly byte[] _lutB = new byte[256];

    /// <summary>
    /// Creates per-channel curves.
    /// </summary>
    /// <param name="master">Curve applied to all channels first, or <see langword="null"/>.</param>
    /// <param name="red">Red curve, or <see langword="null"/>.</param>
    /// <param name="green">Green curve, or <see langword="null"/>.</param>
    /// <param name="blue">Blue curve, or <see langword="null"/>.</param>
    public ChannelCurves(
        IReadOnlyList<(float X, float Y)>? master = null,
        IReadOnlyList<(float X, float Y)>? red = null,
        IReadOnlyList<(float X, float Y)>? green = null,
        IReadOnlyList<(float X, float Y)>? blue = null
    )
    {
        var m = master is null ? null : Curves.NormalizePoints(master);
        var r = red is null ? null : Curves.NormalizePoints(red);
        var g = green is null ? null : Curves.NormalizePoints(green);
        var b = blue is null ? null : Curves.NormalizePoints(blue);

        for (var i = 0; i < 256; i++)
        {
            var x = i / 255f;
            var mx = m is null ? x : Curves.Eval(m, x);
            _lutR[i] = ToByte(r is null ? mx : Curves.Eval(r, mx));
            _lutG[i] = ToByte(g is null ? mx : Curves.Eval(g, mx));
            _lutB[i] = ToByte(b is null ? mx : Curves.Eval(b, mx));
        }
    }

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
        var lutR = _lutR;
        var lutG = _lutG;
        var lutB = _lutB;

        FilterParallelism.ForRows(
            targetLocation,
            y => PixelSimd.ApplyChannelLuts(image.GetRowSpan(y).Slice(left, rowWidth), lutR, lutG, lutB)
        );

        return image;
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)(v * 255f + 0.5f), 0, 255);
}
