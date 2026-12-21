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

namespace ChromaFx.Processing.Filters.Effects;

/// <summary>
/// Composites a radial <see cref="ColorGradient"/> over the target region. Gradient position 0 is
/// the centre and 1 is <see cref="Radius"/>. Centre and radius are relative to the target
/// (radius 1 = half the target diagonal, i.e. centre to corner), so the result is size-independent.
/// </summary>
/// <param name="gradient">Gradient to draw (0 = centre, 1 = edge).</param>
/// <param name="centerX">Centre X (0–1 of target width). Default 0.5.</param>
/// <param name="centerY">Centre Y (0–1 of target height). Default 0.5.</param>
/// <param name="radius">Radius as a fraction of half the target diagonal. Default 1.</param>
/// <param name="opacity">Overall opacity (0–1). Default 1.</param>
public sealed class RadialGradient(
    ColorGradient gradient,
    float centerX = 0.5f,
    float centerY = 0.5f,
    float radius = 1f,
    float opacity = 1f
) : IFilter, IFilterInfo
{
    /// <summary>Gets the gradient.</summary>
    public ColorGradient Gradient { get; } = gradient ?? throw new ArgumentNullException(nameof(gradient));

    /// <summary>Gets the relative centre X.</summary>
    public float CenterX { get; } = centerX;

    /// <summary>Gets the relative centre Y.</summary>
    public float CenterY { get; } = centerY;

    /// <summary>Gets the radius as a fraction of half the target diagonal.</summary>
    public float Radius { get; } = Math.Max(1e-4f, radius);

    /// <summary>Gets the overall opacity (0–1).</summary>
    public float Opacity { get; } = Math.Clamp(opacity, 0f, 1f);

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || Opacity <= 0f)
            return image;

        targetLocation = targetLocation.Normalize(image);
        float w = Math.Max(1, targetLocation.Width - 1);
        float h = Math.Max(1, targetLocation.Height - 1);
        var cx = CenterX * w;
        var cy = CenterY * h;
        var radiusPx = Radius * 0.5f * MathF.Sqrt(w * w + h * h);
        var invRadius = 1f / Math.Max(1e-4f, radiusPx);
        var lut = Gradient.BuildLut(GradientCompositing.LutSize);
        var maxIndex = lut.Length - 1;
        var opacity = Opacity;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                var dy = y - targetLocation.MinY - cy;
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    var dx = x - targetLocation.Left - cx;
                    var t = Math.Clamp(MathF.Sqrt(dx * dx + dy * dy) * invRadius, 0f, 1f);
                    GradientCompositing.Over(ref row[x], lut[(int)(t * maxIndex + 0.5f)], opacity);
                }
            }
        );

        return image;
    }
}
