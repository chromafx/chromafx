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
using ChromaFx.Processing.Filters.Convolution;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Pipelines;

/// <summary>
/// Normal map processing pipeline
/// </summary>
/// <seealso cref="IFilter"/>
/// <remarks>
/// Initializes a new instance of the <see cref="NormalMap"/> class.
/// </remarks>
/// <param name="xDirection">The x direction.</param>
/// <param name="yDirection">The y direction.</param>
public class NormalMap(XDirection xDirection, YDirection yDirection) : IFilter
{
    /// <summary>
    /// Gets or sets the x direction.
    /// </summary>
    /// <value>The x direction.</value>
    public XDirection XDirection { get; set; } = xDirection;

    /// <summary>
    /// Gets or sets the y direction.
    /// </summary>
    /// <value>The y direction.</value>
    public YDirection YDirection { get; set; } = yDirection;

    /// <summary>
    /// Applies the filter to the specified image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="targetLocation">The target location.</param>
    /// <returns>The image</returns>
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        // One clone for Y bump; X bump mutates <paramref name="image"/> in place (was two clones).
        var tempImageY = new Image(image);
        new BumpMap(
            XDirection == XDirection.LeftToRight ? Direction.LeftToRight : Direction.RightToLeft
        ).Apply(image, targetLocation);
        new BumpMap(
            YDirection == YDirection.TopToBottom ? Direction.TopToBottom : Direction.BottomToTop
        ).Apply(tempImageY, targetLocation);
        Parallel.For(
            targetLocation.MinY,
            targetLocation.MaxY,
            y =>
            {
                var row = image.GetRowSpan(y);
                var rowX = row; // image now holds X bump
                var rowY = tempImageY.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; ++x)
                {
                    var tempVector = new Vector3(
                        rowX[x].R / 255f,
                        rowY[x].R / 255f,
                        1f
                    );

                    tempVector = Vector3.Normalize(tempVector);
                    tempVector = new Vector3(
                        tempVector.X + 1.0f,
                        tempVector.Y + 1f,
                        tempVector.Z + 1f
                    );
                    tempVector /= 2.0f;

                    row[x].R = (byte)(tempVector.X * 255);
                    row[x].G = (byte)(tempVector.Y * 255);
                    row[x].B = (byte)(tempVector.Z * 255);
                }
            }
        );
        return image;
    }
}
