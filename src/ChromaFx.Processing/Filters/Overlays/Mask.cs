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

namespace ChromaFx.Processing.Filters.Overlays;

/// <summary>
/// Per-pixel weight (0–1) that controls where <see cref="MaskedFilter"/> applies a filter.
/// Weights are evaluated against the unfiltered input image. Create with
/// <see cref="Radial"/>, <see cref="Linear"/>, <see cref="Luma"/>, or <see cref="FromImage"/>;
/// <see cref="Invert"/> flips any mask.
/// </summary>
public sealed class Mask
{
    private enum Kind
    {
        Radial,
        Linear,
        Luma,
        Image,
    }

    private readonly Kind _kind;
    private readonly float _a;
    private readonly float _b;
    private readonly float _c;
    private readonly float _d;
    private readonly Image? _image;

    private Mask(Kind kind, float a, float b, float c, float d, Image? image, bool inverted)
    {
        _kind = kind;
        _a = a;
        _b = b;
        _c = c;
        _d = d;
        _image = image;
        Inverted = inverted;
    }

    /// <summary>Gets whether the weights are inverted (1 − w).</summary>
    public bool Inverted { get; }

    /// <summary>
    /// Radial mask: weight 1 inside <paramref name="innerRadius"/>, easing to 0 at
    /// <paramref name="outerRadius"/>. Radii are in short-side units (distance / min(width, height)),
    /// so the shape stays circular. Invert it to affect the surroundings instead of the center.
    /// </summary>
    /// <param name="centerX">Normalized horizontal center (0–1). Default 0.5.</param>
    /// <param name="centerY">Normalized vertical center (0–1). Default 0.5.</param>
    /// <param name="innerRadius">Fully weighted radius. Default 0.2.</param>
    /// <param name="outerRadius">Zero-weight radius (≥ inner). Default 0.6.</param>
    public static Mask Radial(
        float centerX = 0.5f,
        float centerY = 0.5f,
        float innerRadius = 0.2f,
        float outerRadius = 0.6f
    )
    {
        var inner = Math.Max(0f, innerRadius);
        return new Mask(Kind.Radial, centerX, centerY, inner, Math.Max(inner, outerRadius), null, false);
    }

    /// <summary>
    /// Linear ramp: weight 0 at (<paramref name="x0"/>, <paramref name="y0"/>) rising to 1 at
    /// (<paramref name="x1"/>, <paramref name="y1"/>), clamped beyond the endpoints. Coordinates are
    /// normalized (0–1). The default is a top-to-bottom ramp (graduated filter).
    /// </summary>
    public static Mask Linear(float x0 = 0.5f, float y0 = 0f, float x1 = 0.5f, float y1 = 1f) =>
        new(Kind.Linear, x0, y0, x1, y1, null, false);

    /// <summary>
    /// Luminance mask: weight 0 at or below <paramref name="low"/> rising smoothly to 1 at or above
    /// <paramref name="high"/> (BT.709 luma, 0–1). Use it to target highlights; invert for shadows.
    /// </summary>
    public static Mask Luma(float low = 0.25f, float high = 0.75f)
    {
        var lo = Math.Clamp(low, 0f, 1f);
        return new Mask(Kind.Luma, lo, Math.Clamp(Math.Max(lo, high), 0f, 1f), 0f, 0f, null, false);
    }

    /// <summary>
    /// Mask from an image: weight is luma × alpha. The mask image is stretched (nearest neighbor)
    /// over the target, so any size works. The image is copied.
    /// </summary>
    public static Mask FromImage(Image mask)
    {
        ArgumentNullException.ThrowIfNull(mask);
        if (mask.Width <= 0 || mask.Height <= 0)
            throw new ArgumentException("Mask image must not be empty.", nameof(mask));
        return new Mask(Kind.Image, 0f, 0f, 0f, 0f, mask.Clone(), false);
    }

    /// <summary>Returns a mask whose weights are 1 − w.</summary>
    public Mask Invert() => new(_kind, _a, _b, _c, _d, _image, !Inverted);

    /// <summary>Gets the weight (0–1) at pixel (<paramref name="x"/>, <paramref name="y"/>) of <paramref name="source"/>.</summary>
    public float GetWeight(Image source, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(source);
        Span<float> w = stackalloc float[1];
        FillRow(source, y, x, x + 1, w);
        return w[0];
    }

    internal void FillRow(Image source, int y, int left, int right, Span<float> weights)
    {
        var width = source.Width;
        var height = source.Height;
        switch (_kind)
        {
            case Kind.Radial:
            {
                var cx = _a * width;
                var cy = _b * height;
                var inv = RadialFalloff.InverseShortSide(width, height);
                for (var x = left; x < right; x++)
                {
                    var d = RadialFalloff.Distance(x, y, cx, cy, inv);
                    weights[x - left] = 1f - RadialFalloff.SmoothStep(_c, _d, d);
                }

                break;
            }
            case Kind.Linear:
            {
                var dx = _c - _a;
                var dy = _d - _b;
                var lenSq = dx * dx + dy * dy;
                var py = (y + 0.5f) / height - _b;
                for (var x = left; x < right; x++)
                {
                    var px = (x + 0.5f) / width - _a;
                    weights[x - left] = lenSq > 0f ? Math.Clamp((px * dx + py * dy) / lenSq, 0f, 1f) : 1f;
                }

                break;
            }
            case Kind.Luma:
            {
                var row = source.GetRowSpan(y);
                for (var x = left; x < right; x++)
                {
                    var p = row[x];
                    var l = (0.2126f * p.R + 0.7152f * p.G + 0.0722f * p.B) / 255f;
                    weights[x - left] = RadialFalloff.SmoothStep(_a, _b, l);
                }

                break;
            }
            default:
            {
                var img = _image!;
                var my = Math.Min(img.Height - 1, (int)((long)y * img.Height / height));
                var row = img.GetRowSpan(my);
                for (var x = left; x < right; x++)
                {
                    var mx = Math.Min(img.Width - 1, (int)((long)x * img.Width / width));
                    var p = row[mx];
                    var l = (0.2126f * p.R + 0.7152f * p.G + 0.0722f * p.B) / 255f;
                    weights[x - left] = l * (p.A / 255f);
                }

                break;
            }
        }

        if (Inverted)
        {
            for (var i = 0; i < right - left; i++)
                weights[i] = 1f - weights[i];
        }
    }
}
