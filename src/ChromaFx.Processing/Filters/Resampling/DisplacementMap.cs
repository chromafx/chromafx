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

namespace ChromaFx.Processing.Filters.Resampling;

/// <summary>
/// Displaces pixels using a map image: the map's red channel drives horizontal offset and green
/// drives vertical offset (128 = no shift, 0 / 255 = exactly full negative / positive). The map is
/// stretched over the target region, so any map size works. Samples are bilinear and clamped to
/// the image edge.
/// </summary>
public sealed class DisplacementMap : IFilter, IFilterInfo
{
    /// <summary>
    /// Creates a displacement filter. The map is cloned, so later edits to it have no effect.
    /// </summary>
    /// <param name="map">Displacement map (R = X offset, G = Y offset).</param>
    /// <param name="amountX">Maximum horizontal offset in pixels. Default 8.</param>
    /// <param name="amountY">Maximum vertical offset in pixels. Default 8.</param>
    public DisplacementMap(Image map, float amountX = 8f, float amountY = 8f)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (map.Width <= 0 || map.Height <= 0)
            throw new ArgumentException("Displacement map must not be empty.", nameof(map));

        Map = map.Clone();
        AmountX = amountX;
        AmountY = amountY;
    }

    /// <summary>Gets the displacement map.</summary>
    public Image Map { get; }

    /// <summary>Gets the maximum horizontal offset in pixels.</summary>
    public float AmountX { get; }

    /// <summary>Gets the maximum vertical offset in pixels.</summary>
    public float AmountY { get; }

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || (AmountX == 0f && AmountY == 0f))
            return image;

        targetLocation = targetLocation.Normalize(image);
        var w = image.Width;
        var h = image.Height;
        var tw = targetLocation.Width;
        var th = targetLocation.Height;
        var map = Map;
        var mapScaleX = map.Width / (float)tw;
        var mapScaleY = map.Height / (float)th;
        var source = FilterBufferPool.RentTightCopy(image);

        try
        {
            FilterParallelism.ForRows(
                targetLocation,
                y =>
                {
                    var row = image.GetRowSpan(y);
                    var my = Math.Min(map.Height - 1, (int)((y - targetLocation.MinY) * mapScaleY));
                    var mapRow = map.GetRowSpan(my);
                    for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                    {
                        var mx = Math.Min(map.Width - 1, (int)((x - targetLocation.Left) * mapScaleX));
                        var m = mapRow[mx];
                        var dx = Offset(m.R) * AmountX;
                        var dy = Offset(m.G) * AmountY;
                        var sx = Math.Clamp(x + dx, 0f, w - 1);
                        var sy = Math.Clamp(y + dy, 0f, h - 1);
                        row[x] = PixelSampling.Bilinear(source, w, h, sx, sy);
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

    // Exact at 0 → −1, 128 → 0, 255 → +1.
    private static float Offset(byte v) => v >= 128 ? (v - 128) / 127f : (v - 128) / 128f;
}
