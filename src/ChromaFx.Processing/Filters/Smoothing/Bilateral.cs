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

namespace ChromaFx.Processing.Filters.Smoothing;

/// <summary>
/// Edge-preserving bilateral smoothing: each neighbour is weighted by spatial distance (Gaussian,
/// <see cref="SigmaSpatial"/>) and by color difference (Gaussian, <see cref="SigmaRange"/>), so flat
/// areas blur while strong edges stay sharp. Neighbourhood is limited to the target region.
/// Alpha is preserved. Cost grows with radius².
/// </summary>
/// <param name="radius">Neighbourhood radius in pixels (0–<see cref="MaxRadius"/>). Default 3.</param>
/// <param name="sigmaSpatial">Spatial Gaussian sigma in pixels. Default 2.</param>
/// <param name="sigmaRange">Color Gaussian sigma (0–1 of full range). Smaller keeps more edges. Default 0.1.</param>
public sealed class Bilateral(int radius = 3, float sigmaSpatial = 2f, float sigmaRange = 0.1f)
    : IFilter,
        IFilterInfo
{
    /// <summary>Maximum radius (DoS guard).</summary>
    public const int MaxRadius = 256;

    /// <summary>Gets the neighbourhood radius.</summary>
    public int Radius { get; } = Math.Clamp(radius, 0, MaxRadius);

    /// <summary>Gets the spatial sigma in pixels.</summary>
    public float SigmaSpatial { get; } = Math.Max(0.1f, sigmaSpatial);

    /// <summary>Gets the color sigma (0–1).</summary>
    public float SigmaRange { get; } = Math.Max(1e-3f, sigmaRange);

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        var r = Radius;
        if (r <= 0 || image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var side = 2 * r + 1;
        var spatial = new float[side * side];
        var invTwoSs = 1f / (2f * SigmaSpatial * SigmaSpatial);
        for (var dy = -r; dy <= r; dy++)
        for (var dx = -r; dx <= r; dx++)
            spatial[(dy + r) * side + dx + r] = MathF.Exp(-(dx * dx + dy * dy) * invTwoSs);

        // Range weight indexed by summed absolute RGB difference (0–765).
        var range = new float[766];
        var invTwoSr = 1f / (2f * SigmaRange * SigmaRange);
        for (var d = 0; d < range.Length; d++)
        {
            var dn = d / 765f;
            range[d] = MathF.Exp(-dn * dn * invTwoSr);
        }

        var width = image.Width;
        var left = targetLocation.Left;
        var right = targetLocation.Right;
        var minY = targetLocation.MinY;
        var maxY = targetLocation.MaxY;
        var source = FilterBufferPool.RentTightCopy(image);

        try
        {
            FilterParallelism.ForRows(
                targetLocation,
                y =>
                {
                    var row = image.GetRowSpan(y);
                    var y0 = Math.Max(minY, y - r);
                    var y1 = Math.Min(maxY - 1, y + r);
                    for (var x = left; x < right; x++)
                    {
                        var center = source[y * width + x];
                        var x0 = Math.Max(left, x - r);
                        var x1 = Math.Min(right - 1, x + r);
                        float sumR = 0f, sumG = 0f, sumB = 0f, sumW = 0f;

                        for (var ny = y0; ny <= y1; ny++)
                        {
                            var srow = ny * width;
                            var wrow = (ny - y + r) * side + r - x;
                            for (var nx = x0; nx <= x1; nx++)
                            {
                                var n = source[srow + nx];
                                var diff =
                                    Math.Abs(n.R - center.R)
                                    + Math.Abs(n.G - center.G)
                                    + Math.Abs(n.B - center.B);
                                var wgt = spatial[wrow + nx] * range[diff];
                                sumR += n.R * wgt;
                                sumG += n.G * wgt;
                                sumB += n.B * wgt;
                                sumW += wgt;
                            }
                        }

                        var inv = 1f / sumW;
                        row[x] = new Color(
                            (byte)Math.Clamp((int)(sumR * inv + 0.5f), 0, 255),
                            (byte)Math.Clamp((int)(sumG * inv + 0.5f), 0, 255),
                            (byte)Math.Clamp((int)(sumB * inv + 0.5f), 0, 255),
                            center.A
                        );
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
