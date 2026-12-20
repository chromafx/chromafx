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
using ChromaFx.Processing.Filters.Resampling;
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
    /// <param name="sizing">How to size the overlay to the target region.</param>
    public Blend(
        Image image,
        float alpha,
        BlendMode mode,
        Rectangle sourceLocation = default,
        BlendOverlaySizing sizing = BlendOverlaySizing.None
    )
        : this(image, alpha, mode, sourceLocation, sizing, cloneOverlay: true) { }

    /// <summary>
    /// Creates a blend that reads <paramref name="image"/> in place (no clone). The overlay
    /// must not be mutated while this filter is used. Prefer the public constructors when the
    /// overlay may be shared or reused.
    /// </summary>
    public static Blend SharingOverlay(
        Image image,
        float alpha,
        BlendMode mode,
        Rectangle sourceLocation = default,
        BlendOverlaySizing sizing = BlendOverlaySizing.None
    ) => new(image, alpha, mode, sourceLocation, sizing, cloneOverlay: false);

    private Blend(
        Image image,
        float alpha,
        BlendMode mode,
        Rectangle sourceLocation,
        BlendOverlaySizing sizing,
        bool cloneOverlay
    )
    {
        ArgumentNullException.ThrowIfNull(image);
        Alpha = alpha;
        Mode = mode;
        Sizing = sizing;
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
    /// Gets how the overlay is sized to the target region.
    /// </summary>
    public BlendOverlaySizing Sizing { get; }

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
        var overlay = Image;
        var sourceLoc = SourceLocation;

        if (Sizing != BlendOverlaySizing.None && targetLocation.Width > 0 && targetLocation.Height > 0)
        {
            var srcImg =
                sourceLoc.Left == 0
                && sourceLoc.MinY == 0
                && sourceLoc.Width == overlay.Width
                && sourceLoc.Height == overlay.Height
                    ? overlay
                    : overlay.Clone(ctx => ctx.Crop(sourceLoc));

            var tw = targetLocation.Width;
            var th = targetLocation.Height;

            if (Sizing == BlendOverlaySizing.Stretch)
            {
                if (srcImg.Width != tw || srcImg.Height != th)
                    srcImg = srcImg.Clone(ctx => ctx.Resize(tw, th, ResamplingFilter.Bilinear));
                overlay = srcImg;
                sourceLoc = new Rectangle(0, 0, overlay.Width, overlay.Height);
            }
            else if (Sizing == BlendOverlaySizing.Fit)
            {
                var (fw, fh) = Resize.FitWithin(srcImg.Width, srcImg.Height, tw, th);
                if (srcImg.Width != fw || srcImg.Height != fh)
                    srcImg = srcImg.Clone(ctx => ctx.Resize(fw, fh, ResamplingFilter.Bilinear));
                overlay = srcImg;
                sourceLoc = new Rectangle(0, 0, overlay.Width, overlay.Height);
                var ox = targetLocation.Left + (tw - fw) / 2;
                var oy = targetLocation.MinY + (th - fh) / 2;
                targetLocation = new Rectangle(ox, oy, fw, fh);
            }
            else if (Sizing == BlendOverlaySizing.Cover)
            {
                if (srcImg.Width != tw || srcImg.Height != th)
                    srcImg = srcImg.Clone(ctx => ctx.ResizeCover(tw, th, ResamplingFilter.Bilinear));
                overlay = srcImg;
                sourceLoc = new Rectangle(0, 0, overlay.Width, overlay.Height);
            }
        }

        var height = Math.Min(
            targetLocation.MaxY - targetLocation.MinY,
            sourceLoc.MaxY - sourceLoc.MinY
        );
        if (height <= 0)
            return image;

        var width = Math.Min(targetLocation.Width, sourceLoc.Width);
        var mode = Mode;
        var opacity = Math.Clamp(Alpha, 0f, 1f);
        var targetLeft = targetLocation.Left;
        var sourceLeft = sourceLoc.Left;
        var targetBottom = targetLocation.MinY;
        var sourceBottom = sourceLoc.MinY;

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
                        // Match prior Alpha-matrix bake: (byte)(src.A * opacity), then blend.
                        var scaledA =
                            opacity >= 1f
                                ? src.A
                                : (byte)Math.Clamp(src.A * opacity, 0f, 255f);
                        if (scaledA == 0)
                            continue;
                        if (scaledA == 255)
                        {
                            targetRow[x] = src;
                            continue;
                        }

                        var blended = new Color(src.R, src.G, src.B, scaledA);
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
                        var factor = opacity * (src.A / 255f);
                        if (factor <= 0f)
                            continue;

                        var blended = BlendChannels(dst, src, mode);
                        targetRow[x] = new Color(
                            Lerp(dst.R, blended.R, factor),
                            Lerp(dst.G, blended.G, factor),
                            Lerp(dst.B, blended.B, factor),
                            dst.A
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
            BlendMode.Lighten => new Color(Math.Max(dst.R, src.R), Math.Max(dst.G, src.G), Math.Max(dst.B, src.B), dst.A),
            BlendMode.Darken => new Color(Math.Min(dst.R, src.R), Math.Min(dst.G, src.G), Math.Min(dst.B, src.B), dst.A),
            BlendMode.Add => new Color(
                (byte)Math.Min(255, dst.R + src.R),
                (byte)Math.Min(255, dst.G + src.G),
                (byte)Math.Min(255, dst.B + src.B),
                dst.A
            ),
            BlendMode.ColorDodge => new Color(Dodge(dst.R, src.R), Dodge(dst.G, src.G), Dodge(dst.B, src.B), dst.A),
            BlendMode.ColorBurn => new Color(Burn(dst.R, src.R), Burn(dst.G, src.G), Burn(dst.B, src.B), dst.A),
            BlendMode.HardLight => new Color(Ovl(src.R, dst.R), Ovl(src.G, dst.G), Ovl(src.B, dst.B), dst.A),
            BlendMode.Difference => new Color(
                (byte)Math.Abs(dst.R - src.R),
                (byte)Math.Abs(dst.G - src.G),
                (byte)Math.Abs(dst.B - src.B),
                dst.A
            ),
            BlendMode.Color => SetLum(src, Lum(dst), dst.A),
            BlendMode.Luminosity => SetLum(dst, Lum(src), dst.A),
            _ => src,
        };
    }

    private static byte Dodge(byte a, byte b) =>
        a == 0 ? (byte)0 : b == 255 ? (byte)255 : (byte)Math.Min(255, a * 255 / (255 - b));

    private static byte Burn(byte a, byte b) =>
        a == 255 ? (byte)255 : b == 0 ? (byte)0 : (byte)(255 - Math.Min(255, (255 - a) * 255 / b));

    private static float Lum(Color c) => (0.3f * c.R + 0.59f * c.G + 0.11f * c.B) / 255f;

    // PDF / Photoshop non-separable SetLum with gamut clipping.
    private static Color SetLum(Color c, float targetLum, byte alpha)
    {
        var r = c.R / 255f;
        var g = c.G / 255f;
        var b = c.B / 255f;
        var d = targetLum - (0.3f * r + 0.59f * g + 0.11f * b);
        r += d;
        g += d;
        b += d;

        var l = 0.3f * r + 0.59f * g + 0.11f * b;
        var n = MathF.Min(r, MathF.Min(g, b));
        var x = MathF.Max(r, MathF.Max(g, b));
        if (n < 0f && l != n)
        {
            var s = l / (l - n);
            r = l + (r - l) * s;
            g = l + (g - l) * s;
            b = l + (b - l) * s;
        }
        if (x > 1f && x != l)
        {
            var s = (1f - l) / (x - l);
            r = l + (r - l) * s;
            g = l + (g - l) * s;
            b = l + (b - l) * s;
        }

        return new Color(
            (byte)Math.Clamp((int)(r * 255f + 0.5f), 0, 255),
            (byte)Math.Clamp((int)(g * 255f + 0.5f), 0, 255),
            (byte)Math.Clamp((int)(b * 255f + 0.5f), 0, 255),
            alpha
        );
    }

    private static Color Multiply(Color a, Color b) =>
        new(
            Mul(a.R, b.R),
            Mul(a.G, b.G),
            Mul(a.B, b.B),
            a.A
        );

    private static Color Screen(Color a, Color b) =>
        new(
            Scr(a.R, b.R),
            Scr(a.G, b.G),
            Scr(a.B, b.B),
            a.A
        );

    private static Color Overlay(Color a, Color b) =>
        new(
            Ovl(a.R, b.R),
            Ovl(a.G, b.G),
            Ovl(a.B, b.B),
            a.A
        );

    private static Color SoftLight(Color a, Color b) =>
        new(
            Soft(a.R, b.R),
            Soft(a.G, b.G),
            Soft(a.B, b.B),
            a.A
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
