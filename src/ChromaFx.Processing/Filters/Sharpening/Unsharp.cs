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
using ChromaFx.Processing.Filters.Convolution;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Sharpening;

/// <summary>
/// Does an unsharp filter on an image
/// </summary>
/// <seealso cref="IFilter"/>
/// <remarks>
/// Initializes a new instance of the <see cref="Unsharp"/> class.
/// </remarks>
/// <param name="size">The size.</param>
/// <param name="constant">The constant to scale by (usually 0.2 to 0.7).</param>
public class Unsharp(int size, float constant) : IFilter
{
    /// <summary>
    /// Gets or sets the constant.
    /// </summary>
    /// <value>The constant.</value>
    public float Constant { get; set; } = constant;

    /// <summary>
    /// Gets or sets the size.
    /// </summary>
    /// <value>The size.</value>
    public int Size { get; set; } = size;

    /// <summary>
    /// Applies the filter to the specified image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="targetLocation">The target location.</param>
    /// <returns>The image</returns>
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        var blurred = new Image(image);
        new BoxBlur(Size).Apply(blurred, targetLocation);

        // Match prior Subtract → ColorMatrix(Constant on RGB) → Add chain without a second temp Image.
        var amount = Constant;
        var left = targetLocation.Left;
        var right = targetLocation.Right;
        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var dest = image.GetRowSpan(y);
                var blur = blurred.GetRowSpan(y);
                for (var x = left; x < right; x++)
                {
                    ref var p = ref dest[x];
                    var b = blur[x];
                    p = new Color(
                        SaturatingAdd(p.Red, ScaleChannel(SaturatingSub(p.Red, b.Red), amount)),
                        SaturatingAdd(p.Green, ScaleChannel(SaturatingSub(p.Green, b.Green), amount)),
                        SaturatingAdd(p.Blue, ScaleChannel(SaturatingSub(p.Blue, b.Blue), amount)),
                        SaturatingAdd(p.Alpha, ScaleChannel(SaturatingSub(p.Alpha, b.Alpha), 1f))
                    );
                }
            }
        );
        return image;
    }

    private static byte SaturatingSub(byte left, byte right) =>
        left < right ? (byte)0 : (byte)(left - right);

    private static byte SaturatingAdd(byte left, byte right) =>
        (byte)Math.Min(255, left + right);

    /// <summary>Matches <see cref="ColorMatrix.MatrixFilterBase"/> float scale + truncate-to-byte.</summary>
    private static byte ScaleChannel(byte value, float constant) =>
        (byte)(Math.Clamp(value / 255f * constant, 0f, 1f) * 255f);
}
