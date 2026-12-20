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
using ChromaFx.Core.Colors;
using ChromaFx.Core.Quantization;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters;

/// <summary>
/// Palette quantization (adaptive Core octree or caller-supplied fixed palette) with optional dither.
/// Alpha is preserved. Opaque RGB is snapped to the palette.
/// Ordered dither uses <see cref="OrderedDither.QuantizeBiasScale"/> (~±32 at strength 1).
/// </summary>
public sealed class Quantize : IFilter, IFilterInfo
{
    private readonly IReadOnlyList<Color>? _fixedPalette;

    /// <summary>
    /// Creates an adaptive octree quantizer.
    /// </summary>
    /// <param name="maxColors">Palette size (2–256). Default 256.</param>
    /// <param name="dither">Dither method. Default none.</param>
    /// <param name="strength">Ordered-dither strength (0–1); ignored for error-diffusion methods. Default 0.5.</param>
    /// <param name="useLab">When true, matches colors by CIELAB distance instead of RGB. Default false.</param>
    /// <param name="serpentine">When true, alternates scan direction on odd rows during error diffusion. Default false.</param>
    public Quantize(
        int maxColors = 256,
        DitherMethod dither = DitherMethod.None,
        float strength = 0.5f,
        bool useLab = false,
        bool serpentine = false
    )
    {
        MaxColors = maxColors;
        Dither = dither;
        DitherStrength = strength;
        UseLab = useLab;
        Serpentine = serpentine;
    }

    /// <summary>
    /// Creates a fixed-palette quantizer.
    /// </summary>
    /// <param name="palette">Non-empty fixed palette of colors to snap to.</param>
    /// <param name="dither">Dither method. Default none.</param>
    /// <param name="strength">Ordered-dither strength (0–1); ignored for error-diffusion methods. Default 0.5.</param>
    /// <param name="useLab">When true, matches colors by CIELAB distance instead of RGB. Default false.</param>
    /// <param name="serpentine">When true, alternates scan direction on odd rows during error diffusion. Default false.</param>
    public Quantize(
        IReadOnlyList<Color> palette,
        DitherMethod dither = DitherMethod.None,
        float strength = 0.5f,
        bool useLab = false,
        bool serpentine = false
    )
    {
        ArgumentNullException.ThrowIfNull(palette);
        if (palette.Count == 0)
            throw new ArgumentException("Palette must contain at least one color.", nameof(palette));

        _fixedPalette = palette;
        MaxColors = palette.Count;
        Dither = dither;
        DitherStrength = strength;
        UseLab = useLab;
        Serpentine = serpentine;
    }

    /// <summary>Gets the maximum palette size (or fixed palette length).</summary>
    public int MaxColors { get; }

    /// <summary>Gets the fixed palette, or <c>null</c> when using adaptive octree quantization.</summary>
    public IReadOnlyList<Color>? FixedPalette => _fixedPalette;

    /// <summary>Gets the dither method.</summary>
    public DitherMethod Dither { get; }

    /// <summary>Gets ordered-dither strength.</summary>
    public float DitherStrength { get; }

    /// <summary>Gets ordered-dither strength.</summary>
    [Obsolete("Use DitherStrength instead.")]
    public float Strength => DitherStrength;

    /// <summary>Gets whether CIELAB distance is used for nearest-color matching.</summary>
    public bool UseLab { get; }

    /// <summary>Gets whether error-diffusion dithering uses serpentine row scanning.</summary>
    public bool Serpentine { get; }

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);

        Octree? octree = null;
        IReadOnlyList<Color> palette;

        if (_fixedPalette is not null)
        {
            palette = _fixedPalette;
        }
        else
        {
            var colors = Math.Clamp(MaxColors, 2, 256);
            var bits = Math.Max(1, Octree.BitsNeeded(colors));

            octree = new Octree(bits);
            for (var y = targetLocation.MinY; y < targetLocation.MaxY; y++)
            {
                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    if (row[x].A == 0)
                        continue;
                    octree.AddColor(row[x]);
                }
            }

            if (octree.Leaves == 0)
                return image;

            var adaptive = octree.Palettize(Math.Min(colors, Math.Max(1, octree.Leaves)));
            if (adaptive.Count == 0)
                return image;
            palette = adaptive;
        }

        var labPalette = UseLab ? Palette.ToLab(palette) : null;

        return Dither switch
        {
            DitherMethod.FloydSteinberg
            or DitherMethod.Atkinson
            or DitherMethod.JarvisJudiceNinke
            or DitherMethod.Stucki
            or DitherMethod.Sierra
            or DitherMethod.SierraLite => ApplyErrorDiffusion(
                image,
                targetLocation,
                palette,
                labPalette
            ),
            DitherMethod.Bayer2x2
            or DitherMethod.Bayer4x4
            or DitherMethod.Bayer8x8
            or DitherMethod.BlueNoise => ApplyOrdered(
                image,
                targetLocation,
                octree,
                palette,
                labPalette
            ),
            _ => ApplyNearest(image, targetLocation, octree, palette, labPalette),
        };
    }

    private static Image ApplyNearest(
        Image image,
        Rectangle target,
        Octree? octree,
        IReadOnlyList<Color> palette,
        (float L, float A, float B)[]? labPalette
    )
    {
        FilterParallelism.ForRows(
            target,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = target.Left; x < target.Right; x++)
                {
                    ref var pixel = ref row[x];
                    if (pixel.A == 0)
                        continue;
                    var mapped = Map(octree, palette, labPalette, pixel);
                    pixel.R = mapped.R;
                    pixel.G = mapped.G;
                    pixel.B = mapped.B;
                }
            }
        );
        return image;
    }

    private Image ApplyOrdered(
        Image image,
        Rectangle target,
        Octree? octree,
        IReadOnlyList<Color> palette,
        (float L, float A, float B)[]? labPalette
    )
    {
        var amount = Math.Clamp(DitherStrength, 0f, 1f);
        var ordered = (OrderedDitherMethod)Dither;
        var side = OrderedDither.GetMatrixSide(ordered);
        var mask = side - 1;
        var biases = OrderedDither.BuildBiasTable(
            ordered,
            amount,
            OrderedDither.QuantizeBiasScale
        );
        if (biases.Length == 0)
            return ApplyNearest(image, target, octree, palette, labPalette);

        FilterParallelism.ForRows(
            target,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = target.Left; x < target.Right; x++)
                {
                    ref var pixel = ref row[x];
                    if (pixel.A == 0)
                        continue;

                    var bias = biases[(y & mask) * side + (x & mask)];
                    var sample = new Color(
                        ClampByte(pixel.R + bias),
                        ClampByte(pixel.G + bias),
                        ClampByte(pixel.B + bias),
                        pixel.A
                    );
                    var mapped = Map(octree, palette, labPalette, sample);
                    pixel.R = mapped.R;
                    pixel.G = mapped.G;
                    pixel.B = mapped.B;
                }
            }
        );
        return image;
    }

    private Image ApplyErrorDiffusion(
        Image image,
        Rectangle target,
        IReadOnlyList<Color> palette,
        (float L, float A, float B)[]? labPalette
    )
    {
        var w = target.Width;
        var h = target.Height;
        var len = w * h;
        var errR = FilterBufferPool.RentFloat(len);
        var errG = FilterBufferPool.RentFloat(len);
        var errB = FilterBufferPool.RentFloat(len);
        Array.Clear(errR, 0, len);
        Array.Clear(errG, 0, len);
        Array.Clear(errB, 0, len);

        var kernel = GetKernel(Dither);

        try
        {
            for (var y = 0; y < h; y++)
            {
                var row = image.GetRowSpan(target.MinY + y);
                var reverse = Serpentine && (y & 1) == 1;
                var dir = reverse ? -1 : 1;
                var xStart = reverse ? w - 1 : 0;
                var xEnd = reverse ? -1 : w;

                for (var x = xStart; x != xEnd; x += dir)
                {
                    var px = target.Left + x;
                    ref var pixel = ref row[px];
                    if (pixel.A == 0)
                        continue;

                    var i = y * w + x;
                    var r = Math.Clamp(pixel.R + errR[i], 0f, 255f);
                    var g = Math.Clamp(pixel.G + errG[i], 0f, 255f);
                    var b = Math.Clamp(pixel.B + errB[i], 0f, 255f);
                    var rb = (byte)(r + 0.5f);
                    var gb = (byte)(g + 0.5f);
                    var bb = (byte)(b + 0.5f);
                    var chosen =
                        labPalette is not null
                            ? Palette.NearestLab(palette, labPalette, rb, gb, bb)
                            : Palette.NearestRgb(palette, rb, gb, bb);
                    pixel.R = chosen.R;
                    pixel.G = chosen.G;
                    pixel.B = chosen.B;

                    var er = r - chosen.R;
                    var eg = g - chosen.G;
                    var eb = b - chosen.B;

                    for (var k = 0; k < kernel.Length; k++)
                    {
                        var tap = kernel[k];
                        var xx = x + tap.Dx * dir;
                        var yy = y + tap.Dy;
                        if ((uint)xx >= (uint)w || (uint)yy >= (uint)h)
                            continue;
                        var ti = yy * w + xx;
                        errR[ti] += er * tap.Weight;
                        errG[ti] += eg * tap.Weight;
                        errB[ti] += eb * tap.Weight;
                    }
                }
            }
        }
        finally
        {
            FilterBufferPool.Return(errR);
            FilterBufferPool.Return(errG);
            FilterBufferPool.Return(errB);
        }

        return image;
    }

    private static Color Map(
        Octree? octree,
        IReadOnlyList<Color> palette,
        (float L, float A, float B)[]? labPalette,
        Color sample
    )
    {
        if (labPalette is not null)
        {
            var nearestLab = Palette.NearestLab(palette, labPalette, sample.R, sample.G, sample.B);
            return new Color(nearestLab.R, nearestLab.G, nearestLab.B, sample.A);
        }

        if (octree is not null && octree.TryGetPaletteIndex(sample, out var idx))
        {
            idx = Math.Clamp(idx, 0, palette.Count - 1);
            var c = palette[idx];
            return new Color(c.R, c.G, c.B, sample.A);
        }

        var nearest = Palette.NearestRgb(palette, sample.R, sample.G, sample.B);
        return new Color(nearest.R, nearest.G, nearest.B, sample.A);
    }

    private readonly record struct DiffusionTap(int Dx, int Dy, float Weight);

    private static readonly DiffusionTap[] FloydSteinbergKernel =
    [
        new(1, 0, 7f / 16f),
        new(-1, 1, 3f / 16f),
        new(0, 1, 5f / 16f),
        new(1, 1, 1f / 16f),
    ];

    private static readonly DiffusionTap[] AtkinsonKernel =
    [
        new(1, 0, 1f / 8f),
        new(2, 0, 1f / 8f),
        new(-1, 1, 1f / 8f),
        new(0, 1, 1f / 8f),
        new(1, 1, 1f / 8f),
        new(0, 2, 1f / 8f),
    ];

    private static readonly DiffusionTap[] JjnKernel =
    [
        new(1, 0, 7f / 48f),
        new(2, 0, 5f / 48f),
        new(-2, 1, 3f / 48f),
        new(-1, 1, 5f / 48f),
        new(0, 1, 7f / 48f),
        new(1, 1, 5f / 48f),
        new(2, 1, 3f / 48f),
        new(-2, 2, 1f / 48f),
        new(-1, 2, 3f / 48f),
        new(0, 2, 5f / 48f),
        new(1, 2, 3f / 48f),
        new(2, 2, 1f / 48f),
    ];

    private static readonly DiffusionTap[] StuckiKernel =
    [
        new(1, 0, 8f / 42f),
        new(2, 0, 4f / 42f),
        new(-2, 1, 2f / 42f),
        new(-1, 1, 4f / 42f),
        new(0, 1, 8f / 42f),
        new(1, 1, 4f / 42f),
        new(2, 1, 2f / 42f),
        new(-2, 2, 1f / 42f),
        new(-1, 2, 2f / 42f),
        new(0, 2, 4f / 42f),
        new(1, 2, 2f / 42f),
        new(2, 2, 1f / 42f),
    ];

    private static readonly DiffusionTap[] SierraKernel =
    [
        new(1, 0, 5f / 32f),
        new(2, 0, 3f / 32f),
        new(-2, 1, 2f / 32f),
        new(-1, 1, 4f / 32f),
        new(0, 1, 5f / 32f),
        new(1, 1, 4f / 32f),
        new(2, 1, 2f / 32f),
        new(-1, 2, 2f / 32f),
        new(0, 2, 3f / 32f),
        new(1, 2, 2f / 32f),
    ];

    private static readonly DiffusionTap[] SierraLiteKernel =
    [
        new(1, 0, 2f / 4f),
        new(-1, 1, 1f / 4f),
        new(0, 1, 1f / 4f),
    ];

    private static DiffusionTap[] GetKernel(DitherMethod method) =>
        method switch
        {
            DitherMethod.Atkinson => AtkinsonKernel,
            DitherMethod.JarvisJudiceNinke => JjnKernel,
            DitherMethod.Stucki => StuckiKernel,
            DitherMethod.Sierra => SierraKernel,
            DitherMethod.SierraLite => SierraLiteKernel,
            _ => FloydSteinbergKernel,
        };

    private static byte ClampByte(int v) => (byte)Math.Clamp(v, 0, 255);
}
