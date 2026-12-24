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
using ChromaFx.Processing.Analysis;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Overlays;

/// <summary>
/// Radial lighting: a bright, slightly washed-out hot zone around a center that falls off into
/// darkness (on-camera flash, stage spot). Distances are measured in short-side units, so the pool
/// of light stays circular and looks the same at any resolution. Highlights roll off softly instead
/// of clipping. Pixel alpha is preserved.
/// </summary>
/// <param name="strength">Overall effect strength (0 = none, 1 = full; up to 2). Default 0.6.</param>
/// <param name="centerX">Normalized horizontal center (0–1). Default 0.5.</param>
/// <param name="centerY">Normalized vertical center (0–1). Default 0.5.</param>
/// <param name="radius">Hot-zone radius in short-side units. Darkening runs from 1× to 3× this radius. Default 0.32.</param>
/// <param name="brightness">Gain added at the center at strength 1 (0.5 = +50%). Default 0.5.</param>
/// <param name="falloff">Gain removed beyond the hot zone at strength 1 (0–1). Default 0.7.</param>
/// <param name="desaturation">Desaturation in the hot zone at strength 1 (0–1). Default 0.35.</param>
/// <param name="autoCenter">
/// When true, the center comes from <see cref="ImageAnalysis.EstimateSubject"/> on the input image
/// and <paramref name="centerX"/> / <paramref name="centerY"/> are ignored. Default false.
/// </param>
public sealed class Spotlight(
    float strength = 0.6f,
    float centerX = 0.5f,
    float centerY = 0.5f,
    float radius = 0.32f,
    float brightness = 0.5f,
    float falloff = 0.7f,
    float desaturation = 0.35f,
    bool autoCenter = false
) : IFilter, IFilterInfo
{
    private const float Knee = 200f;
    private const float Headroom = 255f - Knee;

    /// <summary>Gets the effect strength (0–2).</summary>
    public float Strength { get; } = Math.Clamp(strength, 0f, 2f);

    /// <summary>Gets the normalized horizontal center.</summary>
    public float CenterX { get; } = centerX;

    /// <summary>Gets the normalized vertical center.</summary>
    public float CenterY { get; } = centerY;

    /// <summary>Gets the hot-zone radius in short-side units.</summary>
    public float Radius { get; } = radius > 0f ? radius : 0.32f;

    /// <summary>Gets the center gain at strength 1.</summary>
    public float Brightness { get; } = Math.Max(0f, brightness);

    /// <summary>Gets the outer darkening at strength 1.</summary>
    public float Falloff { get; } = Math.Clamp(falloff, 0f, 1f);

    /// <summary>Gets the hot-zone desaturation at strength 1.</summary>
    public float Desaturation { get; } = Math.Clamp(desaturation, 0f, 1f);

    /// <summary>Gets whether the center is estimated from the image.</summary>
    public bool AutoCenter { get; } = autoCenter;

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || Strength <= 0f)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var ncx = CenterX;
        var ncy = CenterY;
        if (AutoCenter)
        {
            var subject = ImageAnalysis.EstimateSubject(image);
            ncx = subject.CenterX;
            ncy = subject.CenterY;
        }

        var cx = ncx * image.Width;
        var cy = ncy * image.Height;
        var inv = RadialFalloff.InverseShortSide(image.Width, image.Height);
        var strengthValue = Strength;
        var radiusValue = Radius;
        var hotGain = Brightness;
        var darkGain = Falloff;
        var desat = Desaturation;

        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    var d = RadialFalloff.Distance(x, y, cx, cy, inv);
                    var hot = RadialFalloff.Gaussian(d, radiusValue);
                    var dark = RadialFalloff.SmoothStep(radiusValue, radiusValue * 3f, d);
                    var gain = Math.Max(0f, 1f + strengthValue * (hotGain * hot - darkGain * dark));

                    var c = row[x];
                    var r = c.R * gain;
                    var g = c.G * gain;
                    var b = c.B * gain;
                    var k = desat * strengthValue * hot;
                    if (k > 0f)
                    {
                        var l = 0.299f * r + 0.587f * g + 0.114f * b;
                        r += (l - r) * k;
                        g += (l - g) * k;
                        b += (l - b) * k;
                    }

                    row[x] = new Color(Shoulder(r), Shoulder(g), Shoulder(b), c.A);
                }
            }
        );

        return image;
    }

    private static byte Shoulder(float v)
    {
        if (v > Knee)
            v = Knee + Headroom * (1f - MathF.Exp(-(v - Knee) / Headroom));
        return (byte)Math.Clamp((int)(v + 0.5f), 0, 255);
    }
}
