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
using System.Numerics;
using ChromaFx.Processing.Filters;
using ChromaFx.Processing.Filters.Binary;
using ChromaFx.Processing.Filters.ColorMatrix;
using ChromaFx.Processing.Filters.Convolution;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Filters.Morphology;
using ChromaFx.Processing.Filters.Normalization;
using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Filters.Pipelines;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Filters.Sharpening;
using ChromaFx.Processing.Filters.Smoothing;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing;

/// <summary>
/// Additional fluent operations for <see cref="IImageProcessingContext"/>.
/// </summary>
public static class ImageProcessingContextExtensions
{
    /// <summary>
    /// Applies a box blur of the given kernel size.
    /// </summary>
    public static IImageProcessingContext BoxBlur(
        this IImageProcessingContext context,
        int size = 3
    ) => context.Apply(new BoxBlur(size));

    /// <summary>
    /// Adjusts saturation (−1…1).
    /// </summary>
    public static IImageProcessingContext Saturation(
        this IImageProcessingContext context,
        float value
    ) => context.Apply(new Saturation(value));

    /// <summary>
    /// Rotates hue by degrees (0…360).
    /// </summary>
    public static IImageProcessingContext Hue(this IImageProcessingContext context, float degrees) =>
        context.Apply(new Hue(degrees));

    /// <summary>
    /// Morphological dilation.
    /// </summary>
    public static IImageProcessingContext Dilate(
        this IImageProcessingContext context,
        int apertureRadius = 1
    ) => context.Apply(new Dilate(apertureRadius));

    /// <summary>
    /// Morphological erosion (constrict).
    /// </summary>
    public static IImageProcessingContext Erode(
        this IImageProcessingContext context,
        int apertureRadius = 1
    ) => context.Apply(new Erode(apertureRadius));

    /// <summary>
    /// Adds noise (0–255 channel jitter amount).
    /// </summary>
    public static IImageProcessingContext Noise(this IImageProcessingContext context, byte amount) =>
        context.Apply(new Noise(amount));

    /// <summary>
    /// Soft film-like grain (luminance-weighted, optional chroma). Amount/size/colorAmount are 0–1
    /// except size (0.25–16 px). Optional seed for reproducibility.
    /// </summary>
    public static IImageProcessingContext FilmGrain(
        this IImageProcessingContext context,
        float amount = 0.35f,
        float size = 1.25f,
        float colorAmount = 0.12f,
        int? seed = null
    ) => context.Apply(new FilmGrain(amount, size, colorAmount, seed));

    /// <summary>
    /// Pixelates the image.
    /// </summary>
    public static IImageProcessingContext Pixelate(
        this IImageProcessingContext context,
        int pixelSize
    ) => context.Apply(new Pixelate(pixelSize));

    /// <summary>
    /// Sepia tone.
    /// </summary>
    public static IImageProcessingContext Sepia(this IImageProcessingContext context) =>
        context.Apply(new Sepia());

    /// <summary>
    /// Emboss convolution.
    /// </summary>
    public static IImageProcessingContext Emboss(this IImageProcessingContext context) =>
        context.Apply(new Emboss());

    /// <summary>
    /// Sobel emboss.
    /// </summary>
    public static IImageProcessingContext SobelEmboss(this IImageProcessingContext context) =>
        context.Apply(new SobelEmboss());

    /// <summary>
    /// Stretch contrast normalization.
    /// </summary>
    public static IImageProcessingContext StretchContrast(this IImageProcessingContext context) =>
        context.Apply(new StretchContrast());

    /// <summary>
    /// Histogram equalize.
    /// </summary>
    public static IImageProcessingContext Equalize(this IImageProcessingContext context) =>
        context.Apply(new Equalize());

    /// <summary>
    /// Adaptive histogram equalize.
    /// </summary>
    public static IImageProcessingContext AdaptiveEqualize(
        this IImageProcessingContext context,
        int radius = 64
    ) => context.Apply(new AdaptiveEqualize(radius));

    /// <summary>
    /// Logarithm normalization.
    /// </summary>
    public static IImageProcessingContext Logarithm(this IImageProcessingContext context) =>
        context.Apply(new Logarithm());

    /// <summary>
    /// Multiplies RGB by <paramref name="value"/> (alpha matrix).
    /// </summary>
    public static IImageProcessingContext Alpha(this IImageProcessingContext context, float value) =>
        context.Apply(new Alpha(value));

    /// <summary>
    /// Tints toward a blackbody illuminant (Helland Kelvin→RGB multiply). Not white balance.
    /// </summary>
    public static IImageProcessingContext KelvinTint(
        this IImageProcessingContext context,
        double kelvin
    ) => context.Apply(new KelvinTint(kelvin));

    /// <summary>
    /// Green↔magenta tint (−1…1; positive = green).
    /// </summary>
    public static IImageProcessingContext Tint(this IImageProcessingContext context, float amount) =>
        context.Apply(new Tint(amount));

    /// <summary>
    /// Corrects white balance for a known illuminant Kelvin (optional green↔magenta tint).
    /// </summary>
    public static IImageProcessingContext WhiteBalance(
        this IImageProcessingContext context,
        double kelvin,
        float tint = 0f
    ) => context.Apply(new WhiteBalance(kelvin, tint));

    /// <summary>
    /// Auto white-balance via Gray World or White Patch.
    /// </summary>
    public static IImageProcessingContext AutoWhiteBalance(
        this IImageProcessingContext context,
        AutoWhiteBalanceMethod method = AutoWhiteBalanceMethod.GrayWorld,
        float whitePatchPercentile = 99f
    ) => context.Apply(new AutoWhiteBalance(method, whitePatchPercentile));

    /// <summary>
    /// Kodachrome color matrix.
    /// </summary>
    public static IImageProcessingContext Kodachrome(
        this IImageProcessingContext context,
        float strength = 1f
    ) => context.Apply(new Kodachrome(strength));

    /// <summary>
    /// Polaroid processing pipeline.
    /// </summary>
    public static IImageProcessingContext Polaroid(this IImageProcessingContext context) =>
        context.Apply(new Polaroid());

    /// <summary>
    /// Lomograph processing pipeline.
    /// </summary>
    public static IImageProcessingContext Lomograph(this IImageProcessingContext context) =>
        context.Apply(new Lomograph());

    /// <summary>
    /// Median smooth.
    /// </summary>
    public static IImageProcessingContext Median(
        this IImageProcessingContext context,
        int apertureRadius = 1
    ) => context.Apply(new Median(apertureRadius));

    /// <summary>
    /// Kuwahara smooth.
    /// </summary>
    public static IImageProcessingContext Kuwahara(
        this IImageProcessingContext context,
        int apertureRadius = 3
    ) => context.Apply(new Kuwahara(apertureRadius));

    /// <summary>
    /// Symmetric nearest-neighbor blur.
    /// </summary>
    public static IImageProcessingContext SnnBlur(
        this IImageProcessingContext context,
        int apertureRadius = 1
    ) => context.Apply(new SnnBlur(apertureRadius));

    /// <summary>
    /// Unsharp mask.
    /// </summary>
    public static IImageProcessingContext Unsharp(
        this IImageProcessingContext context,
        int size = 3,
        float amount = 0.5f
    ) => context.Apply(new Unsharp(size, amount));

    /// <summary>
    /// Posterize to the given number of tonal divisions.
    /// </summary>
    public static IImageProcessingContext Posterize(
        this IImageProcessingContext context,
        int divisions = 4
    ) => context.Apply(new Posterize(divisions));

    /// <summary>
    /// Solarize above the threshold (0…1).
    /// </summary>
    public static IImageProcessingContext Solarize(
        this IImageProcessingContext context,
        float threshold = 0.5f
    ) => context.Apply(new Solarize(threshold));

    /// <summary>
    /// Spatial jitter.
    /// </summary>
    public static IImageProcessingContext Jitter(
        this IImageProcessingContext context,
        int amount = 5
    ) => context.Apply(new Jitter(amount));

    /// <summary>
    /// Soft glow overlay.
    /// </summary>
    public static IImageProcessingContext Glow(
        this IImageProcessingContext context,
        Color color,
        float xRadius = 0.5f,
        float yRadius = 0.5f
    ) => context.Apply(new Glow(color, xRadius, yRadius));

    /// <summary>
    /// Vignette overlay.
    /// </summary>
    public static IImageProcessingContext Vignette(
        this IImageProcessingContext context,
        Color color,
        float xRadius = 0.5f,
        float yRadius = 0.5f,
        float innerRadius = 0f,
        float centerX = 0.5f,
        float centerY = 0.5f
    ) => context.Apply(new Vignette(color, xRadius, yRadius, innerRadius, centerX, centerY));

    /// <summary>
    /// Blend another image (normal alpha composite by default).
    /// </summary>
    public static IImageProcessingContext Blend(
        this IImageProcessingContext context,
        Image overlay,
        float alpha,
        Rectangle sourceLocation = default
    ) => context.Apply(new Blend(overlay, alpha, sourceLocation));

    /// <summary>
    /// Blend another image with a Photoshop-style mode (Multiply / Screen / Overlay / SoftLight).
    /// </summary>
    public static IImageProcessingContext Blend(
        this IImageProcessingContext context,
        Image overlay,
        float alpha,
        BlendMode mode,
        Rectangle sourceLocation = default
    ) => context.Apply(new Blend(overlay, alpha, mode, sourceLocation));

    /// <summary>
    /// Draws <paramref name="overlay"/> at (<paramref name="x"/>, <paramref name="y"/>) via alpha blend.
    /// </summary>
    public static IImageProcessingContext DrawImage(
        this IImageProcessingContext context,
        Image overlay,
        int x,
        int y,
        float alpha = 1f,
        BlendMode mode = BlendMode.Normal
    )
    {
        ArgumentNullException.ThrowIfNull(overlay);
        return context.Apply(
            new Blend(overlay, alpha, mode),
            new Rectangle(x, y, overlay.Width, overlay.Height)
        );
    }

    /// <summary>
    /// Draws <paramref name="overlay"/> into <paramref name="destination"/> (optionally sampling
    /// <paramref name="sourceLocation"/> of the overlay).
    /// </summary>
    public static IImageProcessingContext DrawImage(
        this IImageProcessingContext context,
        Image overlay,
        Rectangle destination,
        float alpha = 1f,
        BlendMode mode = BlendMode.Normal,
        Rectangle sourceLocation = default
    ) => context.Apply(new Blend(overlay, alpha, mode, sourceLocation), destination);

    /// <summary>
    /// Remap tonal levels (input/output black–white + midtone gamma). Parameters are 0–1.
    /// </summary>
    public static IImageProcessingContext Levels(
        this IImageProcessingContext context,
        float inBlack = 0f,
        float inWhite = 1f,
        float gamma = 1f,
        float outBlack = 0f,
        float outWhite = 1f
    ) => context.Apply(new Levels(inBlack, inWhite, gamma, outBlack, outWhite));

    /// <summary>
    /// Master RGB tone curve (piecewise-linear). Three-point form: black / mid / white (0–1).
    /// </summary>
    public static IImageProcessingContext Curves(
        this IImageProcessingContext context,
        float black = 0f,
        float mid = 0.5f,
        float white = 1f
    ) => context.Apply(new Curves(black, mid, white));

    /// <summary>
    /// Master RGB tone curve from custom control points (0–1).
    /// </summary>
    public static IImageProcessingContext Curves(
        this IImageProcessingContext context,
        IReadOnlyList<(float X, float Y)> points
    ) => context.Apply(new Curves(points));

    /// <summary>
    /// Greyscale + Laplace edge detect preset.
    /// </summary>
    public static IImageProcessingContext EdgeDetect(this IImageProcessingContext context) =>
        context.Apply(new EdgeDetect());

    /// <summary>
    /// Morphological opening (erode then dilate).
    /// </summary>
    public static IImageProcessingContext MorphOpen(
        this IImageProcessingContext context,
        int apertureRadius = 1
    ) => context.Apply(new MorphOpen(apertureRadius));

    /// <summary>
    /// Morphological closing (dilate then erode).
    /// </summary>
    public static IImageProcessingContext MorphClose(
        this IImageProcessingContext context,
        int apertureRadius = 1
    ) => context.Apply(new MorphClose(apertureRadius));

    /// <summary>
    /// Maps luminance onto a two-color gradient. Defaults to a classic cool→warm look.
    /// </summary>
    public static IImageProcessingContext Duotone(
        this IImageProcessingContext context,
        Color? shadow = null,
        Color? highlight = null
    ) =>
        context.Apply(
            new Duotone(shadow ?? new Color(20, 40, 90), highlight ?? new Color(245, 210, 150))
        );

    /// <summary>
    /// Tints toward a color while keeping luminance.
    /// </summary>
    public static IImageProcessingContext Colorize(
        this IImageProcessingContext context,
        Color tint,
        float amount = 1f
    ) => context.Apply(new Colorize(tint, amount));

    /// <summary>
    /// Directional motion blur.
    /// </summary>
    public static IImageProcessingContext MotionBlur(
        this IImageProcessingContext context,
        int length = 9,
        float angleDegrees = 0f
    ) => context.Apply(new MotionBlur(length, angleDegrees));

    /// <summary>
    /// Lift shadows / compress highlights (−1…1 amounts).
    /// </summary>
    public static IImageProcessingContext ShadowsHighlights(
        this IImageProcessingContext context,
        float shadows = 0.25f,
        float highlights = -0.25f
    ) => context.Apply(new ShadowsHighlights(shadows, highlights));

    /// <summary>
    /// Classic oil-paint look.
    /// </summary>
    public static IImageProcessingContext OilPaint(
        this IImageProcessingContext context,
        int radius = 3,
        int levels = 20
    ) => context.Apply(new OilPaint(radius, levels));

    /// <summary>
    /// Octree palette quantization (2–256 colors) with optional dither. Alpha preserved.
    /// </summary>
    /// <summary>
    /// Horizontally smears chroma (Cb/Cr) while preserving luma (Y).
    /// </summary>
    public static IImageProcessingContext ChromaBleed(
        this IImageProcessingContext context,
        int radius = 3,
        float amount = 1f
    ) => context.Apply(new ChromaBleed(radius, amount));

    /// <summary>
    /// Adds noise to chroma (Cb/Cr) channels only, leaving luma (Y) intact.
    /// </summary>
    public static IImageProcessingContext ChromaNoise(
        this IImageProcessingContext context,
        float amount = 0.15f,
        int? seed = null
    ) => context.Apply(new ChromaNoise(amount, seed));

    /// <summary>
    /// Sharpens the luma (Y) channel only, avoiding color fringing.
    /// </summary>
    public static IImageProcessingContext LumaSharpen(
        this IImageProcessingContext context,
        float amount = 0.6f,
        int radius = 1
    ) => context.Apply(new LumaSharpen(amount, radius));

    /// <summary>
    /// Simulates 4:2:0, 4:2:2, or 4:1:1 chroma subsampling.
    /// </summary>
    public static IImageProcessingContext ChromaSubsample(
        this IImageProcessingContext context,
        ChromaSubsamplingMode mode = ChromaSubsamplingMode.Ratio420
    ) => context.Apply(new ChromaSubsample(mode));

    public static IImageProcessingContext Quantize(
        this IImageProcessingContext context,
        int maxColors = 256,
        DitherMethod dither = DitherMethod.None,
        float strength = 0.5f,
        bool useLab = false,
        bool serpentine = false
    ) => context.Apply(new Quantize(maxColors, dither, strength, useLab, serpentine));

    /// <summary>
    /// Quantizes the image to a caller-supplied fixed palette with optional dithering.
    /// </summary>
    public static IImageProcessingContext Quantize(
        this IImageProcessingContext context,
        IReadOnlyList<Color> palette,
        DitherMethod dither = DitherMethod.None,
        float strength = 0.5f,
        bool useLab = false,
        bool serpentine = false
    ) => context.Apply(new Quantize(palette, dither, strength, useLab, serpentine));

    /// <summary>
    /// Adaptive threshold.
    /// </summary>
    public static IImageProcessingContext AdaptiveThreshold(
        this IImageProcessingContext context,
        int apertureRadius = 10,
        float threshold = 0.5f,
        Color? dark = null,
        Color? light = null
    ) =>
        context.Apply(
            new AdaptiveThreshold(
                apertureRadius,
                dark ?? Color.Black,
                light ?? Color.White,
                threshold
            )
        );

    /// <summary>
    /// Canny edge detection pipeline.
    /// </summary>
    public static IImageProcessingContext Canny(
        this IImageProcessingContext context,
        float threshold1 = 0.01f,
        float threshold2 = 0.17f,
        Color? edge = null,
        Color? background = null
    ) =>
        context.Apply(
            new CannyEdgeDetection(
                edge ?? Color.White,
                background ?? Color.Black,
                threshold1,
                threshold2
            )
        );

    /// <summary>
    /// Draws an anti-aliased line.
    /// </summary>
    public static IImageProcessingContext DrawLine(
        this IImageProcessingContext context,
        Color color,
        int x1,
        int y1,
        int x2,
        int y2
    ) => context.Apply(new Filters.Drawing.Line(color, x1, y1, x2, y2));

    /// <summary>
    /// Draws text onto the image using a <see cref="Filters.Drawing.BitmapFont"/>.
    /// </summary>
    public static IImageProcessingContext DrawText(
        this IImageProcessingContext context,
        string text,
        Filters.Drawing.BitmapFont font,
        int x,
        int y,
        Color color,
        int scale = 1,
        int letterSpacing = 0
    ) =>
        context.Apply(
            new Filters.Drawing.DrawText(text, font, x, y, color, scale, letterSpacing)
        );

    /// <summary>
    /// Draws an open polyline. <paramref name="strokeWidth"/> 1 is anti-aliased; larger widths use an opaque square brush.
    /// </summary>
    public static IImageProcessingContext DrawPolyline(
        this IImageProcessingContext context,
        Color color,
        int strokeWidth,
        params Vector2[] points
    ) =>
        context.Apply(new Filters.Drawing.Polyline(color, points) { StrokeWidth = strokeWidth });

    /// <summary>
    /// Draws an open polyline with stroke width 1.
    /// </summary>
    public static IImageProcessingContext DrawPolyline(
        this IImageProcessingContext context,
        Color color,
        params Vector2[] points
    ) => context.DrawPolyline(color, 1, points);

    /// <summary>
    /// Draws a closed polygon (filled or stroked).
    /// </summary>
    public static IImageProcessingContext DrawPolygon(
        this IImageProcessingContext context,
        Color color,
        bool filled,
        params Vector2[] points
    ) => context.Apply(new Filters.Drawing.Polygon(color, filled, points));

    /// <summary>
    /// Draws a closed polygon outline with the given stroke width.
    /// </summary>
    public static IImageProcessingContext DrawPolygon(
        this IImageProcessingContext context,
        Color color,
        bool filled,
        int strokeWidth,
        params Vector2[] points
    ) =>
        context.Apply(
            new Filters.Drawing.Polygon(color, filled, points) { StrokeWidth = strokeWidth }
        );

    /// <summary>
    /// 4-connected flood fill from a seed pixel (exact color match).
    /// </summary>
    public static IImageProcessingContext FloodFill(
        this IImageProcessingContext context,
        Color color,
        int x,
        int y
    ) => context.Apply(new Filters.Drawing.FloodFill(color, x, y));

    /// <summary>
    /// Skews by X/Y angles in degrees.
    /// </summary>
    public static IImageProcessingContext Skew(
        this IImageProcessingContext context,
        float xAngle,
        float yAngle,
        ResamplingFilter filter = ResamplingFilter.NearestNeighbor
    ) => context.Apply(new Skew(xAngle, yAngle, filter));

    /// <summary>
    /// Perspective-style trapezoid warp. Positive horizontal insets the top edge; positive vertical insets the left.
    /// </summary>
    public static IImageProcessingContext Perspective(
        this IImageProcessingContext context,
        float horizontal = 0f,
        float vertical = 0f
    ) => context.Apply(new Perspective(horizontal, vertical));

    /// <summary>
    /// Translates by pixel deltas.
    /// </summary>
    public static IImageProcessingContext Translate(
        this IImageProcessingContext context,
        int xDelta,
        int yDelta
    ) => context.Apply(new Translate(xDelta, yDelta));

    /// <summary>
    /// Resizes the canvas without resampling the existing pixels.
    /// </summary>
    public static IImageProcessingContext ResizeCanvas(
        this IImageProcessingContext context,
        int width,
        int height,
        ResizeAnchor options = ResizeAnchor.UpperLeft
    ) => context.Apply(new ResizeCanvas(width, height, options));

    /// <summary>
    /// Aspect-fit resize inside <paramref name="maxWidth"/>×<paramref name="maxHeight"/>.
    /// No-ops when the image already fits (unless <paramref name="allowUpscale"/>).
    /// </summary>
    public static IImageProcessingContext ResizeFit(
        this IImageProcessingContext context,
        int maxWidth,
        int maxHeight,
        ResamplingFilter filter = ResamplingFilter.Bilinear,
        bool allowUpscale = false
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        var image = context.Image;
        var (w, h) = Resize.FitWithin(
            image.Width,
            image.Height,
            maxWidth,
            maxHeight,
            allowUpscale
        );
        if (w == image.Width && h == image.Height)
            return context;
        return context.Resize(w, h, filter);
    }

    /// <summary>
    /// Aspect-fit resize so the longer edge is at most <paramref name="maxEdge"/>.
    /// </summary>
    public static IImageProcessingContext ResizeFitMaxEdge(
        this IImageProcessingContext context,
        int maxEdge,
        ResamplingFilter filter = ResamplingFilter.Bilinear,
        bool allowUpscale = false
    ) => context.ResizeFit(maxEdge, maxEdge, filter, allowUpscale);

    /// <summary>
    /// Applies a black-and-white (high-contrast) matrix.
    /// </summary>
    public static IImageProcessingContext BlackWhite(this IImageProcessingContext context) =>
        context.Apply(new BlackWhite());

    /// <summary>
    /// Keeps the red channel only.
    /// </summary>
    public static IImageProcessingContext RedChannel(this IImageProcessingContext context) =>
        context.Apply(new RedChannel());

    /// <summary>
    /// Keeps the green channel only.
    /// </summary>
    public static IImageProcessingContext GreenChannel(this IImageProcessingContext context) =>
        context.Apply(new GreenChannel());

    /// <summary>
    /// Keeps the blue channel only.
    /// </summary>
    public static IImageProcessingContext BlueChannel(this IImageProcessingContext context) =>
        context.Apply(new BlueChannel());

    /// <summary>
    /// Applies a custom 5×5 color matrix.
    /// </summary>
    public static IImageProcessingContext ColorMatrix(
        this IImageProcessingContext context,
        Matrix5x5 matrix
    ) => context.Apply(new ColorMatrix(matrix));

    /// <summary>
    /// Replaces <paramref name="source"/> with <paramref name="target"/> within <paramref name="epsilon"/>.
    /// </summary>
    public static IImageProcessingContext Replace(
        this IImageProcessingContext context,
        Color source,
        Color target,
        float epsilon = 0f
    ) => context.Apply(new Replace(source, target, epsilon));

    /// <summary>
    /// Rec. 601 grayscale matrix (fluent <see cref="IImageProcessingContext.Grayscale"/> uses Rec. 709).
    /// </summary>
    public static IImageProcessingContext Grayscale601(this IImageProcessingContext context) =>
        context.Apply(new Grayscale601());

    /// <summary>
    /// Threshold with custom replacement colors.
    /// </summary>
    public static IImageProcessingContext Threshold(
        this IImageProcessingContext context,
        Color color1,
        Color color2,
        float threshold
    ) => context.Apply(new Threshold(color1, color2, threshold));

    /// <summary>
    /// Applies <paramref name="filter"/> at <paramref name="amount"/> strength (0–1) by blending
    /// the filtered result over the input image.
    /// </summary>
    public static IImageProcessingContext Apply(
        this IImageProcessingContext context,
        IFilter filter,
        float amount,
        Rectangle targetLocation = default
    ) => context.Apply(new Mix(filter, amount), targetLocation);

    /// <summary>
    /// Scales the image to completely cover <paramref name="width"/>×<paramref name="height"/> while
    /// preserving aspect ratio, then crops the excess using <paramref name="anchor"/>.
    /// </summary>
    public static IImageProcessingContext ResizeCover(
        this IImageProcessingContext context,
        int width,
        int height,
        ResamplingFilter filter = ResamplingFilter.Bilinear,
        ResizeAnchor anchor = ResizeAnchor.Center
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        var img = context.Image;
        if (img.Width <= 0 || img.Height <= 0)
            return context;

        var scale = Math.Max((double)width / img.Width, (double)height / img.Height);
        var scaledW = Math.Max(width, (int)Math.Round(img.Width * scale));
        var scaledH = Math.Max(height, (int)Math.Round(img.Height * scale));
        context.Resize(scaledW, scaledH, filter);

        var x = anchor == ResizeAnchor.Center ? (scaledW - width) / 2 : 0;
        var y = anchor == ResizeAnchor.Center ? (scaledH - height) / 2 : 0;
        return context.Crop(new Rectangle(x, y, width, height));
    }

    /// <summary>
    /// Fits the image inside <paramref name="width"/>×<paramref name="height"/> while preserving
    /// aspect ratio, then pads onto a <paramref name="width"/>×<paramref name="height"/> canvas
    /// filled with <paramref name="padColor"/>.
    /// </summary>
    public static IImageProcessingContext ResizePad(
        this IImageProcessingContext context,
        int width,
        int height,
        Color padColor = default,
        ResamplingFilter filter = ResamplingFilter.Bilinear,
        ResizeAnchor anchor = ResizeAnchor.Center
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        var img = context.Image;
        if (img.Width <= 0 || img.Height <= 0)
            return context;

        var (fitW, fitH) = Resize.FitWithin(img.Width, img.Height, width, height, allowUpscale: true);
        if (fitW != img.Width || fitH != img.Height)
            context.Resize(fitW, fitH, filter);

        if (img.Width == width && img.Height == height)
            return context;

        var canvas = new Image(width, height);
        canvas.Fill(padColor);
        var dx = anchor == ResizeAnchor.Center ? (width - img.Width) / 2 : 0;
        var dy = anchor == ResizeAnchor.Center ? (height - img.Height) / 2 : 0;
        for (var y = 0; y < img.Height; y++)
            img.GetRowSpan(y).CopyTo(canvas.GetRowSpan(dy + y).Slice(dx, img.Width));

        img.ReCreate(width, height, canvas.PixelSpan.Slice(0, width * height));
        return context;
    }

    /// <summary>
    /// Crops the image to the largest rectangle matching <paramref name="aspectWidth"/>:<paramref name="aspectHeight"/>
    /// using <paramref name="anchor"/>.
    /// </summary>
    public static IImageProcessingContext CropToAspect(
        this IImageProcessingContext context,
        int aspectWidth,
        int aspectHeight,
        ResizeAnchor anchor = ResizeAnchor.Center
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspectWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspectHeight);

        var img = context.Image;
        if (img.Width <= 0 || img.Height <= 0)
            return context;

        var targetAspect = (double)aspectWidth / aspectHeight;
        var currentAspect = (double)img.Width / img.Height;
        int cropW, cropH;
        if (currentAspect > targetAspect)
        {
            cropH = img.Height;
            cropW = Math.Clamp((int)Math.Round(cropH * targetAspect), 1, img.Width);
        }
        else
        {
            cropW = img.Width;
            cropH = Math.Clamp((int)Math.Round(cropW / targetAspect), 1, img.Height);
        }

        var x = anchor == ResizeAnchor.Center ? (img.Width - cropW) / 2 : 0;
        var y = anchor == ResizeAnchor.Center ? (img.Height - cropH) / 2 : 0;
        return context.Crop(new Rectangle(x, y, cropW, cropH));
    }

    /// <summary>
    /// Composites a linear gradient (endpoints relative to the image, 0–1).
    /// </summary>
    public static IImageProcessingContext LinearGradient(
        this IImageProcessingContext context,
        ColorGradient gradient,
        float x0 = 0f,
        float y0 = 0f,
        float x1 = 1f,
        float y1 = 0f,
        float opacity = 1f
    ) => context.Apply(new LinearGradient(gradient, x0, y0, x1, y1, opacity));

    /// <summary>
    /// Composites a radial gradient (centre relative to the image; radius 1 = centre to corner).
    /// </summary>
    public static IImageProcessingContext RadialGradient(
        this IImageProcessingContext context,
        ColorGradient gradient,
        float centerX = 0.5f,
        float centerY = 0.5f,
        float radius = 1f,
        float opacity = 1f
    ) => context.Apply(new RadialGradient(gradient, centerX, centerY, radius, opacity));

    /// <summary>
    /// Maps luma through a gradient (shadows → 0, highlights → 1).
    /// </summary>
    public static IImageProcessingContext GradientMap(
        this IImageProcessingContext context,
        ColorGradient gradient,
        float amount = 1f
    ) => context.Apply(new GradientMap(gradient, amount));

    /// <summary>
    /// Applies per-channel tone curves (master first, then R / G / B).
    /// </summary>
    public static IImageProcessingContext ChannelCurves(
        this IImageProcessingContext context,
        IReadOnlyList<(float X, float Y)> master = null,
        IReadOnlyList<(float X, float Y)> red = null,
        IReadOnlyList<(float X, float Y)> green = null,
        IReadOnlyList<(float X, float Y)> blue = null
    ) => context.Apply(new ChannelCurves(master, red, green, blue));

    /// <summary>
    /// Applies a 3D LUT; <paramref name="amount"/> below 1 blends toward the original.
    /// </summary>
    public static IImageProcessingContext Lut3D(
        this IImageProcessingContext context,
        Lut3D lut,
        float amount = 1f
    ) => amount >= 1f ? context.Apply(lut) : context.Apply(new Mix(lut, amount));

    /// <summary>
    /// Adjusts exposure in stops (optional linear-light highlight roll-off).
    /// </summary>
    public static IImageProcessingContext Exposure(
        this IImageProcessingContext context,
        float stops,
        float? softClipKnee = null
    ) => context.Apply(new Exposure(stops, softClipKnee));

    /// <summary>
    /// Rolls off highlights above <paramref name="knee"/>.
    /// </summary>
    public static IImageProcessingContext SoftClip(
        this IImageProcessingContext context,
        float knee = 0.75f
    ) => context.Apply(new SoftClip(knee));

    /// <summary>
    /// Radial lens distortion: positive = barrel, negative = pincushion.
    /// </summary>
    public static IImageProcessingContext LensDistortion(
        this IImageProcessingContext context,
        float amount = 0.1f,
        Color? border = null
    ) => context.Apply(new LensDistortion(amount, border));

    /// <summary>
    /// Shifts rows horizontally (sine wobble plus optional seeded jitter).
    /// </summary>
    public static IImageProcessingContext RowShift(
        this IImageProcessingContext context,
        float amplitude = 4f,
        float period = 32f,
        float phase = 0f,
        float jitter = 0f,
        int? seed = null,
        bool wrap = false
    ) => context.Apply(new RowShift(amplitude, period, phase, jitter, seed, wrap));

    /// <summary>
    /// Displaces pixels by a map (R = X offset, G = Y offset; 128 = none).
    /// </summary>
    public static IImageProcessingContext DisplacementMap(
        this IImageProcessingContext context,
        Image map,
        float amountX = 8f,
        float amountY = 8f
    ) => context.Apply(new DisplacementMap(map, amountX, amountY));

    /// <summary>
    /// Edge-preserving bilateral smoothing.
    /// </summary>
    public static IImageProcessingContext Bilateral(
        this IImageProcessingContext context,
        int radius = 3,
        float sigmaSpatial = 2f,
        float sigmaRange = 0.1f
    ) => context.Apply(new Bilateral(radius, sigmaSpatial, sigmaRange));

    /// <summary>
    /// Replaces a random fraction of pixels with salt (white) or pepper (black).
    /// </summary>
    public static IImageProcessingContext SaltAndPepper(
        this IImageProcessingContext context,
        float amount = 0.02f,
        int? seed = null,
        Color? salt = null,
        Color? pepper = null
    ) => context.Apply(new SaltAndPepper(amount, seed, salt, pepper));

    /// <summary>
    /// Luma-weighted Gaussian noise (stronger in shadows by default).
    /// </summary>
    public static IImageProcessingContext LumaNoise(
        this IImageProcessingContext context,
        float amount = 0.06f,
        float shadows = 1f,
        float highlights = 0.3f,
        bool monochrome = true,
        int? seed = null
    ) => context.Apply(new LumaNoise(amount, shadows, highlights, monochrome, seed));

    /// <summary>
    /// Radial lighting (on-camera flash / stage spot): hot center falling off into darkness.
    /// Set <paramref name="autoCenter"/> to aim at the estimated subject.
    /// </summary>
    public static IImageProcessingContext Spotlight(
        this IImageProcessingContext context,
        float strength = 0.6f,
        float centerX = 0.5f,
        float centerY = 0.5f,
        float radius = 0.32f,
        float brightness = 0.5f,
        float falloff = 0.7f,
        float desaturation = 0.35f,
        bool autoCenter = false
    ) =>
        context.Apply(
            new Spotlight(strength, centerX, centerY, radius, brightness, falloff, desaturation, autoCenter)
        );

    /// <summary>
    /// Applies <paramref name="filter"/> through <paramref name="mask"/> (per-pixel weight × <paramref name="amount"/>).
    /// The filter sees the whole unmasked image, so blurs blend without seams.
    /// </summary>
    public static IImageProcessingContext Apply(
        this IImageProcessingContext context,
        IFilter filter,
        Mask mask,
        float amount = 1f,
        Rectangle targetLocation = default
    ) => context.Apply(new MaskedFilter(filter, mask, amount), targetLocation);

    /// <summary>
    /// Film dust, hairs, and vertical scratches (resolution-independent layout per seed).
    /// </summary>
    public static IImageProcessingContext DustAndScratches(
        this IImageProcessingContext context,
        float dust = 0.5f,
        float scratches = 0.3f,
        int? seed = null,
        Color? dustColor = null,
        Color? scratchColor = null
    ) => context.Apply(new DustAndScratches(dust, scratches, seed, dustColor, scratchColor));

    /// <summary>
    /// Multiplies by a procedural paper stock (mottle + tooth, tinted off-white).
    /// </summary>
    public static IImageProcessingContext PaperTexture(
        this IImageProcessingContext context,
        float amount = 0.35f,
        float scale = 1f,
        Color? tint = null,
        int? seed = null
    ) => context.Apply(new PaperTexture(amount, scale, tint, seed));

    /// <summary>
    /// Photocopy / laser-toner look: soft threshold to ink and paper with specks and dropouts.
    /// </summary>
    public static IImageProcessingContext Toner(
        this IImageProcessingContext context,
        float threshold = 0.5f,
        float softness = 0.08f,
        float speckle = 0.3f,
        Color? ink = null,
        Color? paper = null,
        int? seed = null
    ) => context.Apply(new Toner(threshold, softness, speckle, ink, paper, seed));

    /// <summary>
    /// Draws anti-aliased seven-segment text (LCD / date-stamp style) with optional skew and glow.
    /// </summary>
    public static IImageProcessingContext DrawSevenSegment(
        this IImageProcessingContext context,
        string text,
        int x,
        int y,
        int digitHeight,
        Color color,
        float skew = 0.12f,
        float glow = 0f
    ) => context.Apply(new Filters.Drawing.DrawSevenSegment(text, x, y, digitHeight, color, skew, glow));
}
