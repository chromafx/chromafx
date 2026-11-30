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

namespace ChromaFx.Processing.Filters.Overlays;

/// <summary>
/// Blends two images together with optional Photoshop-style modes.
/// </summary>
/// <seealso cref="IFilter"/>
public class Blend : IFilter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Blend"/> class (normal alpha blend).
    /// </summary>
    /// <param name="image">The image to apply.</param>
    /// <param name="alpha">The alpha / opacity value for the image (0–1).</param>
    /// <param name="sourceLocation">The source location.</param>
    public Blend(Image image, float alpha, Rectangle sourceLocation = default)
        : this(image, alpha, BlendMode.Normal, sourceLocation) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Blend"/> class.
    /// </summary>
    /// <param name="image">The overlay image.</param>
    /// <param name="alpha">Opacity (0–1). For <see cref="BlendMode.Normal"/> this scales overlay alpha first.</param>
    /// <param name="mode">Blend mode.</param>
    /// <param name="sourceLocation">Region of the overlay to sample.</param>
    public Blend(Image image, float alpha, BlendMode mode, Rectangle sourceLocation = default)
        : this(image, alpha, mode, sourceLocation, cloneOverlay: true) { }

    /// <summary>
    /// Creates a blend that reads <paramref name="image"/> in place (no clone). The overlay
    /// must not be mutated while this filter is used. Prefer the public constructors when the
    /// overlay may be shared or reused.
    /// </summary>
    public static Blend SharingOverlay(
        Image image,
        float alpha,
        BlendMode mode,
        Rectangle sourceLocation = default
    ) => new(image, alpha, mode, sourceLocation, cloneOverlay: false);

    private Blend(
        Image image,
        float alpha,
        BlendMode mode,
        Rectangle sourceLocation,
        bool cloneOverlay
    )
    {
        ArgumentNullException.ThrowIfNull(image);
        Alpha = alpha;
        Mode = mode;
        if (cloneOverlay)
            image = image.Clone();

        Image = image;
        SourceLocation = sourceLocation;
        SourceLocation =
            SourceLocation == default
                ? new Rectangle(0, 0, Image.Width, Image.Height)
                : SourceLocation.Clamp(Image);
    }

    /// <summary>
    /// Gets the opacity / alpha parameter.
    /// </summary>
    public float Alpha { get; }

    /// <summary>
    /// Gets the blend mode.
    /// </summary>
    public BlendMode Mode { get; }

    /// <summary>
    /// Gets the overlay image.
    /// </summary>
    public Image Image { get; }

    /// <summary>
    /// Gets the source location on the overlay.
    /// </summary>
    public Rectangle SourceLocation { get; }

    /// <summary>
    /// Applies the blend.
    /// </summary>
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        var height = Math.Min(
            targetLocation.Top - targetLocation.Bottom,
            SourceLocation.Top - SourceLocation.Bottom
        );
        if (height <= 0)
            return image;

        var width = Math.Min(targetLocation.Width, SourceLocation.Width);
        var mode = Mode;
        var opacity = Math.Clamp(Alpha, 0f, 1f);
        var targetLeft = targetLocation.Left;
        var sourceLeft = SourceLocation.Left;
        var targetBottom = targetLocation.Bottom;
        var sourceBottom = SourceLocation.Bottom;
        var overlay = Image;

        FilterParallelism.ForRows(
            new Rectangle(targetLeft, targetBottom, width, height),
            y1 =>
            {
                var y2 = sourceBottom + (y1 - targetBottom);
                var targetRow = image.GetRowSpan(y1).Slice(targetLeft, width);
                var sourceRow = overlay.GetRowSpan(y2).Slice(sourceLeft, width);

                if (mode == BlendMode.Normal)
                {
                    for (var x = 0; x < width; ++x)
                    {
                        var src = sourceRow[x];
                        // Match prior Alpha-matrix bake: (byte)(src.Alpha * opacity), then blend.
                        var scaledA =
                            opacity >= 1f
                                ? src.Alpha
                                : (byte)Math.Clamp(src.Alpha * opacity, 0f, 255f);
                        if (scaledA == 0)
                            continue;
                        if (scaledA == 255)
                        {
                            targetRow[x] = src;
                            continue;
                        }

                        var blended = new Color(src.Red, src.Green, src.Blue, scaledA);
                        var tempAlpha = scaledA / 255f;
                        targetRow[x] = targetRow[x] * (1f - tempAlpha) + blended * tempAlpha;
                    }
                }
                else
                {
                    for (var x = 0; x < width; ++x)
                    {
                        var dst = targetRow[x];
                        var src = sourceRow[x];
                        var factor = opacity * (src.Alpha / 255f);
                        if (factor <= 0f)
                            continue;

                        var blended = BlendChannels(dst, src, mode);
                        targetRow[x] = new Color(
                            Lerp(dst.Red, blended.Red, factor),
                            Lerp(dst.Green, blended.Green, factor),
                            Lerp(dst.Blue, blended.Blue, factor),
                            dst.Alpha
                        );
                    }
                }
            }
        );

        return image;
    }

    private static Color BlendChannels(Color dst, Color src, BlendMode mode)
    {
        return mode switch
        {
            BlendMode.Multiply => Multiply(dst, src),
            BlendMode.Screen => Screen(dst, src),
            BlendMode.Overlay => Overlay(dst, src),
            BlendMode.SoftLight => SoftLight(dst, src),
            _ => src,
        };
    }

    private static Color Multiply(Color a, Color b) =>
        new(
            Mul(a.Red, b.Red),
            Mul(a.Green, b.Green),
            Mul(a.Blue, b.Blue),
            a.Alpha
        );

    private static Color Screen(Color a, Color b) =>
        new(
            Scr(a.Red, b.Red),
            Scr(a.Green, b.Green),
            Scr(a.Blue, b.Blue),
            a.Alpha
        );

    private static Color Overlay(Color a, Color b) =>
        new(
            Ovl(a.Red, b.Red),
            Ovl(a.Green, b.Green),
            Ovl(a.Blue, b.Blue),
            a.Alpha
        );

    private static Color SoftLight(Color a, Color b) =>
        new(
            Soft(a.Red, b.Red),
            Soft(a.Green, b.Green),
            Soft(a.Blue, b.Blue),
            a.Alpha
        );

    private static byte Mul(byte a, byte b) => (byte)(a * b / 255);

    private static byte Scr(byte a, byte b) => (byte)(255 - (255 - a) * (255 - b) / 255);

    private static byte Ovl(byte a, byte b) =>
        a < 128 ? (byte)(2 * a * b / 255) : (byte)(255 - 2 * (255 - a) * (255 - b) / 255);

    // Pegtop soft-light: (1-2b)*a² + 2b*a  (channels 0–1).
    private static byte Soft(byte a, byte b)
    {
        var af = a / 255f;
        var bf = b / 255f;
        var r = (1f - 2f * bf) * af * af + 2f * bf * af;
        return (byte)Math.Clamp((int)(r * 255f + 0.5f), 0, 255);
    }

    private static byte Lerp(byte a, byte b, float t) =>
        (byte)Math.Clamp((int)(a + (b - a) * t + 0.5f), 0, 255);
}
