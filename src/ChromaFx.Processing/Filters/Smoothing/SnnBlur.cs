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
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Smoothing;

/// <summary>
/// SNN Blur on an image
/// </summary>
/// <seealso cref="IFilter"/>
/// <remarks>
/// Initializes a new instance of the <see cref="SnnBlur"/> class.
/// </remarks>
/// <param name="apertureRadius">The aperture radius.</param>
public class SnnBlur(int apertureRadius) : IFilter
{
    /// <summary>Maximum aperture radius (DoS guard).</summary>
    public const int MaxApertureRadius = 256;

    /// <summary>
    /// Gets or sets the aperture radius.
    /// </summary>
    /// <value>The aperture radius.</value>
    public int ApertureRadius { get; set; } = Math.Clamp(apertureRadius, 0, MaxApertureRadius);

    /// <summary>
    /// Applies the filter to the specified image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="targetLocation">The target location.</param>
    /// <returns>The image</returns>
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        var radius = Math.Clamp(ApertureRadius, 0, MaxApertureRadius);
        if (radius <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var width = image.Width;
        var source = FilterBufferPool.RentTightCopy(image);
        try
        {
            var apertureMin = -radius;
            var apertureMax = radius;
            var left = targetLocation.Left;
            var right = targetLocation.Right;
            var minY = targetLocation.MinY;
            var maxY = targetLocation.MaxY;
            Parallel.For(
                minY,
                maxY,
                y =>
                {
                    var destRow = image.GetRowSpan(y);
                    for (var x = left; x < right; ++x)
                    {
                        uint rValue = 0;
                        uint gValue = 0;
                        uint bValue = 0;
                        var numPixels = 0;
                        var center = source[y * width + x];

                        for (var x2 = apertureMin; x2 < apertureMax; ++x2)
                        {
                            var tempX1 = x + x2;
                            var tempX2 = x - x2;

                            if (
                                tempX1 < left
                                || tempX1 >= right
                                || tempX2 < left
                                || tempX2 >= right
                            )
                                continue;

                            for (var y2 = apertureMin; y2 < apertureMax; ++y2)
                            {
                                var tempY1 = y + y2;
                                var tempY2 = y - y2;

                                if (
                                    tempY1 < minY
                                    || tempY1 >= maxY
                                    || tempY2 < minY
                                    || tempY2 >= maxY
                                )
                                    continue;

                                var tempValue2 = source[tempY1 * width + tempX1];
                                var tempValue3 = source[tempY2 * width + tempX2];

                                if (
                                    Distance.EuclideanSquared(center, tempValue2)
                                    < Distance.EuclideanSquared(center, tempValue3)
                                )
                                {
                                    rValue += tempValue2.R;
                                    gValue += tempValue2.G;
                                    bValue += tempValue2.B;
                                }
                                else
                                {
                                    rValue += tempValue3.R;
                                    gValue += tempValue3.G;
                                    bValue += tempValue3.B;
                                }

                                ++numPixels;
                            }
                        }

                        destRow[x] = new Color(
                            (byte)(rValue / numPixels),
                            (byte)(gValue / numPixels),
                            (byte)(bValue / numPixels),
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
