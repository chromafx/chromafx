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

using System.Numerics;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Overlays;

/// <summary>
/// Adds a vignette effect to an image
/// </summary>
/// <seealso cref="IFilter"/>
/// <remarks>
/// Initializes a new instance of the <see cref="Vignette"/> class.
/// </remarks>
/// <param name="color">The vignette color.</param>
/// <param name="xRadius">The x radius (between 0 and 1).</param>
/// <param name="yRadius">The y radius (between 0 and 1).</param>
public class Vignette(Color color, float xRadius, float yRadius) : IFilter
{
    /// <summary>
    /// Gets or sets the color.
    /// </summary>
    /// <value>The color.</value>
    public Color Color { get; } = color;

    /// <summary>
    /// Gets the x radius.
    /// </summary>
    /// <value>The x radius.</value>
    public float XRadius { get; } = xRadius > 0 ? xRadius : 0.5f;

    /// <summary>
    /// Gets the y radius.
    /// </summary>
    /// <value>The y radius.</value>
    public float YRadius { get; } = yRadius > 0 ? yRadius : 0.5f;

    /// <summary>
    /// Applies the specified image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="targetLocation">The target location.</param>
    /// <returns>The image</returns>
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        var tempX = XRadius * image.Width;
        var tempY = YRadius * image.Height;
        var maxDistance = MathF.Sqrt(tempX * tempX + tempY * tempY);
        var center = image.Center;
        var cx = center.X;
        var cy = center.Y;
        var vignette = (Vector4)Color;
        var left = targetLocation.Left;
        var right = targetLocation.Right;

        Parallel.For(
            targetLocation.MinY,
            targetLocation.MaxY,
            y =>
            {
                var row = image.GetRowSpan(y);
                var dy = y - cy;
                var dySq = dy * dy;
                for (var x = left; x < right; ++x)
                {
                    var dx = x - cx;
                    var distance = MathF.Sqrt(dx * dx + dySq);
                    var sourceColor = (Vector4)row[x];
                    var result = Vector4.Lerp(
                        vignette,
                        sourceColor,
                        1 - 0.9f * (distance / maxDistance)
                    );
                    var tempAlpha = result.W;
                    result = sourceColor * (1 - tempAlpha) + result * sourceColor * tempAlpha;
                    row[x] = result;
                }
            }
        );

        return image;
    }
}