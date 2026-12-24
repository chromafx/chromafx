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

using System.Buffers;
using System.Text;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Core.Quantization;
using ChromaFx.Processing;

namespace ChromaFx.TextArt.Terminal;

/// <summary>
/// DEC Sixel graphics protocol (DCS). Pure managed; octree-quantized RGB palette.
/// </summary>
public static class SixelGraphics
{
    private const byte OpacityThreshold = 128;
    private const int MaxRepeat = 255;
    private const int RleThreshold = 4;

    /// <summary>
    /// Builds a Sixel DCS sequence for <paramref name="image"/>.
    /// </summary>
    /// <param name="image">Source image.</param>
    /// <param name="maxWidth">
    /// Target/max pixel width. 0 = image width (Fit) or invalid (Exact).
    /// </param>
    /// <param name="maxHeight">
    /// Target/max pixel height. 0 = image height (Fit) or invalid (Exact).
    /// </param>
    /// <param name="maxColors">Palette size (1–256); default 256.</param>
    /// <param name="sizeMode">
    /// <see cref="TerminalArtSizeMode.Fit"/> preserves aspect inside the max box
    /// (upscaling allowed). <see cref="TerminalArtSizeMode.Exact"/> stretches to
    /// exactly <paramref name="maxWidth"/>×<paramref name="maxHeight"/>.
    /// </param>
    public static string FromImage(
        Image image,
        int maxWidth = 0,
        int maxHeight = 0,
        int maxColors = 256,
        TerminalArtSizeMode sizeMode = TerminalArtSizeMode.Fit
    )
    {
        var builder = new StringBuilder();
        AppendFromImage(builder, image, maxWidth, maxHeight, maxColors, sizeMode);
        return builder.ToString();
    }

    /// <summary>
    /// Appends a Sixel sequence for <paramref name="image"/> to <paramref name="destination"/>.
    /// </summary>
    public static void AppendFromImage(
        StringBuilder destination,
        Image image,
        int maxWidth = 0,
        int maxHeight = 0,
        int maxColors = 256,
        TerminalArtSizeMode sizeMode = TerminalArtSizeMode.Fit
    )
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(image);
        Validate(maxWidth, maxHeight, maxColors, sizeMode);

        if (image.Width <= 0 || image.Height <= 0)
            return;

        var (width, height) = ResolveSize(
            image.Width,
            image.Height,
            maxWidth,
            maxHeight,
            sizeMode
        );
        var sampleCount = checked(width * height);
        var samples = FilterBufferPool.RentColor(sampleCount);
        var indices = ArrayPool<byte>.Shared.Rent(sampleCount);
        var opaque = ArrayPool<bool>.Shared.Rent(sampleCount);
        try
        {
            SamplePixels(image, width, height, samples.AsSpan(0, sampleCount));

            var octree = new Octree(Octree.BitsNeeded(maxColors));
            for (var i = 0; i < sampleCount; i++)
            {
                if (samples[i].A >= OpacityThreshold)
                    octree.AddColor(samples[i]);
            }

            if (octree.Leaves == 0)
                return;

            var palette = octree.Palettize(Math.Min(maxColors, octree.Leaves));
            if (palette.Count == 0)
                return;

            opaque.AsSpan(0, sampleCount).Clear();
            for (var i = 0; i < sampleCount; i++)
            {
                var pixel = samples[i];
                if (pixel.A < OpacityThreshold)
                    continue;

                opaque[i] = true;
                indices[i] = (byte)MapIndex(octree, palette, pixel);
            }

            Encode(
                destination,
                palette,
                indices.AsSpan(0, sampleCount),
                opaque.AsSpan(0, sampleCount),
                width,
                height
            );
        }
        finally
        {
            FilterBufferPool.Return(samples);
            ArrayPool<byte>.Shared.Return(indices);
            ArrayPool<bool>.Shared.Return(opaque);
        }
    }

    private static void Validate(
        int maxWidth,
        int maxHeight,
        int maxColors,
        TerminalArtSizeMode sizeMode
    )
    {
        if (maxWidth < 0)
            throw new ArgumentOutOfRangeException(nameof(maxWidth), maxWidth, "Must be >= 0.");
        if (maxHeight < 0)
            throw new ArgumentOutOfRangeException(nameof(maxHeight), maxHeight, "Must be >= 0.");
        if (maxColors is < 1 or > 256)
            throw new ArgumentOutOfRangeException(nameof(maxColors), maxColors, "Must be 1–256.");
        if (sizeMode == TerminalArtSizeMode.Exact && (maxWidth <= 0 || maxHeight <= 0))
            throw new ArgumentException(
                "Exact size mode requires maxWidth and maxHeight greater than zero."
            );
    }

    private static (int Width, int Height) ResolveSize(
        int width,
        int height,
        int maxWidth,
        int maxHeight,
        TerminalArtSizeMode sizeMode
    )
    {
        if (sizeMode == TerminalArtSizeMode.Exact)
            return (maxWidth, maxHeight);

        var scaleX = maxWidth > 0 ? (double)maxWidth / width : double.PositiveInfinity;
        var scaleY = maxHeight > 0 ? (double)maxHeight / height : double.PositiveInfinity;
        var scale = Math.Min(scaleX, scaleY);
        if (double.IsInfinity(scale) || Math.Abs(scale - 1.0) < 1e-9)
            return (width, height);

        return (
            Math.Max(1, (int)Math.Round(width * scale)),
            Math.Max(1, (int)Math.Round(height * scale))
        );
    }

    private static void SamplePixels(Image image, int width, int height, Span<Color> samples)
    {
        if (width == image.Width && height == image.Height)
        {
            for (var y = 0; y < height; y++)
                image.GetRowSpan(y).CopyTo(samples.Slice(y * width, width));
            return;
        }

        for (var y = 0; y < height; y++)
        {
            var srcY = Math.Min(image.Height - 1, y * image.Height / height);
            var srcRow = image.GetRowSpan(srcY);
            var dest = samples.Slice(y * width, width);
            for (var x = 0; x < width; x++)
            {
                var srcX = Math.Min(image.Width - 1, x * image.Width / width);
                dest[x] = srcRow[srcX];
            }
        }
    }

    private static int MapIndex(Octree octree, List<Color> palette, Color sample)
    {
        if (octree.TryGetPaletteIndex(sample, out var idx))
            return Math.Clamp(idx, 0, palette.Count - 1);

        return NearestIndex(palette, sample.R, sample.G, sample.B);
    }

    private static int NearestIndex(List<Color> palette, byte r, byte g, byte b)
    {
        var best = 0;
        var bestDist = int.MaxValue;
        for (var i = 0; i < palette.Count; i++)
        {
            var c = palette[i];
            var dr = r - c.R;
            var dg = g - c.G;
            var db = b - c.B;
            var d = dr * dr + dg * dg + db * db;
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }

        return best;
    }

    private static void Encode(
        StringBuilder destination,
        List<Color> palette,
        ReadOnlySpan<byte> indices,
        ReadOnlySpan<bool> opaque,
        int width,
        int height
    )
    {
        destination.EnsureCapacity(destination.Length + width * height + palette.Count * 16 + 64);

        // P1=4 → 1:1 pixel aspect (P1=0/1 means 2:1 on VT340); P2=1 keep background.
        destination.Append("\u001bP4;1;0q\"1;1;");
        destination.Append(width);
        destination.Append(';');
        destination.Append(height);

        for (var i = 0; i < palette.Count; i++)
        {
            var c = palette[i];
            destination.Append('#');
            destination.Append(i);
            destination.Append(";2;");
            destination.Append(ToPercent(c.R));
            destination.Append(';');
            destination.Append(ToPercent(c.G));
            destination.Append(';');
            destination.Append(ToPercent(c.B));
        }

        var paletteLen = palette.Count;
        var sixelLen = checked(paletteLen * width);
        var sixels = ArrayPool<byte>.Shared.Rent(sixelLen);
        var colorsUsed = ArrayPool<bool>.Shared.Rent(paletteLen);
        try
        {
            sixels.AsSpan(0, sixelLen).Clear();
            colorsUsed.AsSpan(0, paletteLen).Clear();
            var bands = (height + 5) / 6;

            for (var band = 0; band < bands; band++)
            {
                for (var colorIndex = 0; colorIndex < paletteLen; colorIndex++)
                {
                    if (!colorsUsed[colorIndex])
                        continue;
                    sixels.AsSpan(colorIndex * width, width).Clear();
                    colorsUsed[colorIndex] = false;
                }

                var y0 = band * 6;
                var yMax = Math.Min(y0 + 6, height);
                for (var y = y0; y < yMax; y++)
                {
                    var bit = (byte)(1 << (y - y0));
                    var row = y * width;
                    for (var x = 0; x < width; x++)
                    {
                        var pixelIdx = row + x;
                        if (!opaque[pixelIdx])
                            continue;

                        var colorIndex = indices[pixelIdx];
                        sixels[colorIndex * width + x] |= bit;
                        colorsUsed[colorIndex] = true;
                    }
                }

                for (var colorIndex = 0; colorIndex < paletteLen; colorIndex++)
                {
                    if (!colorsUsed[colorIndex])
                        continue;

                    destination.Append('#');
                    destination.Append(colorIndex);
                    AppendSixelRow(destination, sixels.AsSpan(colorIndex * width, width));
                    destination.Append('$');
                }

                destination.Append('-');
            }

            destination.Append("\u001b\\");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(sixels);
            ArrayPool<bool>.Shared.Return(colorsUsed);
        }
    }

    private static void AppendSixelRow(StringBuilder destination, ReadOnlySpan<byte> row)
    {
        var x = 0;
        while (x < row.Length)
        {
            var bits = row[x];
            var run = 1;
            while (
                run < MaxRepeat
                && x + run < row.Length
                && row[x + run] == bits
            )
                run++;

            var ch = (char)(0x3F + bits);
            if (run >= RleThreshold)
            {
                destination.Append('!');
                destination.Append(run);
                destination.Append(ch);
            }
            else
            {
                for (var i = 0; i < run; i++)
                    destination.Append(ch);
            }

            x += run;
        }
    }

    private static int ToPercent(byte channel) => (channel * 100 + 127) / 255;
}
