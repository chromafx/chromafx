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
/// Composites a linear <see cref="ColorGradient"/> over the target region. Endpoints are relative
/// to the target (0–1), so the result is size-independent. Stop alpha and <see cref="Opacity"/>
/// control coverage; an opaque gradient at opacity 1 replaces the pixels.
/// </summary>
/// <param name="gradient">Gradient to draw.</param>
/// <param name="x0">Start X (0–1 of target width). Default 0.</param>
/// <param name="y0">Start Y (0–1 of target height). Default 0.</param>
/// <param name="x1">End X (0–1 of target width). Default 1.</param>
/// <param name="y1">End Y (0–1 of target height). Default 0 (horizontal).</param>
/// <param name="opacity">Overall opacity (0–1). Default 1.</param>
public sealed class LinearGradient(
    ColorGradient gradient,
    float x0 = 0f,
    float y0 = 0f,
    float x1 = 1f,
    float y1 = 0f,
    float opacity = 1f
) : IFilter, IFilterInfo
{
    /// <summary>Gets the gradient.</summary>
    public ColorGradient Gradient { get; } = gradient ?? throw new ArgumentNullException(nameof(gradient));

    /// <summary>Gets the relative start X.</summary>
    public float X0 { get; } = x0;

    /// <summary>Gets the relative start Y.</summary>
    public float Y0 { get; } = y0;

    /// <summary>Gets the relative end X.</summary>
    public float X1 { get; } = x1;

    /// <summary>Gets the relative end Y.</summary>
    public float Y1 { get; } = y1;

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
        var sx = X0 * w;
        var sy = Y0 * h;
        var dx = X1 * w - sx;
        var dy = Y1 * h - sy;
        var lenSq = dx * dx + dy * dy;
        var invLenSq = lenSq > 1e-6f ? 1f / lenSq : 0f;
        var lut = Gradient.BuildLut(GradientCompositing.LutSize);
        var maxIndex = lut.Length - 1;
        var opacity = Opacity;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                var py = y - targetLocation.MinY - sy;
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    var px = x - targetLocation.Left - sx;
                    var t = Math.Clamp((px * dx + py * dy) * invLenSq, 0f, 1f);
                    GradientCompositing.Over(ref row[x], lut[(int)(t * maxIndex + 0.5f)], opacity);
                }
            }
        );

        return image;
    }
}
