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

using System.Globalization;
using ChromaFx.Core;

namespace ChromaFx.Processing.Filters.Drawing;

/// <summary>
/// Single raster glyph in a <see cref="BitmapFont"/>.
/// </summary>
public readonly struct BitmapGlyph(
    int width,
    int height,
    int advanceX,
    int offsetX,
    int offsetY,
    byte[] coverage
)
{
    /// <summary>Glyph bitmap width in pixels.</summary>
    public int Width { get; } = width;

    /// <summary>Glyph bitmap height in pixels.</summary>
    public int Height { get; } = height;

    /// <summary>Horizontal cursor advance in pixels.</summary>
    public int AdvanceX { get; } = advanceX;

    /// <summary>Horizontal bearing from cursor X in pixels.</summary>
    public int OffsetX { get; } = offsetX;

    /// <summary>Vertical offset from line top in pixels (y-down).</summary>
    public int OffsetY { get; } = offsetY;

    /// <summary>Row-major coverage bytes (0–255), length <c>Width * Height</c>.</summary>
    public byte[] Coverage { get; } = coverage;
}

/// <summary>
/// Raster bitmap font for <see cref="DrawText"/>. Load from BDF text or a monospace grid <see cref="Image"/>.
/// </summary>
public sealed class BitmapFont
{
    private readonly Dictionary<int, BitmapGlyph> _glyphs;

    /// <summary>
    /// Creates a bitmap font from prebuilt glyphs.
    /// </summary>
    public BitmapFont(int lineHeight, int ascent, IReadOnlyDictionary<int, BitmapGlyph> glyphs)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        if (lineHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(lineHeight), "Line height must be positive.");

        LineHeight = lineHeight;
        Ascent = ascent;
        _glyphs = new Dictionary<int, BitmapGlyph>(glyphs);
    }

    /// <summary>Line height in pixels.</summary>
    public int LineHeight { get; }

    /// <summary>Baseline ascent from the top of the line in pixels.</summary>
    public int Ascent { get; }

    /// <summary>Glyph map keyed by Unicode code point.</summary>
    public IReadOnlyDictionary<int, BitmapGlyph> Glyphs => _glyphs;

    /// <summary>Attempts to retrieve the glyph for <paramref name="codePoint"/>.</summary>
    public bool TryGetGlyph(int codePoint, out BitmapGlyph glyph) =>
        _glyphs.TryGetValue(codePoint, out glyph);

    /// <summary>
    /// Measures the pixel bounding box of <paramref name="text"/> at the given integer <paramref name="scale"/>.
    /// </summary>
    public (int Width, int Height) Measure(string text, int scale = 1, int letterSpacing = 0)
    {
        if (string.IsNullOrEmpty(text))
            return (0, 0);

        scale = Math.Max(1, scale);
        var maxWidth = 0;
        var curWidth = 0;
        var lines = 1;

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '\r')
                continue;
            if (ch == '\n')
            {
                if (curWidth > maxWidth)
                    maxWidth = curWidth;
                curWidth = 0;
                lines++;
                continue;
            }

            if (_glyphs.TryGetValue(ch, out var g) || _glyphs.TryGetValue('?', out g))
                curWidth += (g.AdvanceX + letterSpacing) * scale;
        }

        if (curWidth > maxWidth)
            maxWidth = curWidth;

        return (maxWidth, lines * LineHeight * scale);
    }

    /// <summary>
    /// Parses a standard Adobe BDF 2.1 bitmap font from a string.
    /// </summary>
    public static BitmapFont FromBdf(string bdfContent)
    {
        ArgumentNullException.ThrowIfNull(bdfContent);
        using var reader = new StringReader(bdfContent);
        return FromBdf(reader);
    }

    /// <summary>
    /// Parses a standard Adobe BDF 2.1 bitmap font from a <see cref="TextReader"/>.
    /// </summary>
    public static BitmapFont FromBdf(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var glyphs = new Dictionary<int, BitmapGlyph>();
        var fontHeight = 0;
        var fontAscent = -1;
        var fontDescent = 0;

        var inChar = false;
        var inBitmap = false;
        var encoding = -1;
        var dwidthX = 0;
        var bbxW = 0;
        var bbxH = 0;
        var bbxX = 0;
        var bbxY = 0;
        var bitmapRow = 0;
        byte[]? coverage = null;

        string? rawLine;
        while ((rawLine = reader.ReadLine()) is not null)
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
                continue;

            if (inBitmap)
            {
                if (line.Equals("ENDCHAR", StringComparison.OrdinalIgnoreCase))
                {
                    if (encoding >= 0 && coverage is not null)
                    {
                        var ascent = fontAscent >= 0 ? fontAscent : Math.Max(fontHeight, bbxH + bbxY);
                        var offsetY = ascent - bbxH - bbxY;
                        glyphs[encoding] = new BitmapGlyph(
                            bbxW,
                            bbxH,
                            dwidthX > 0 ? dwidthX : bbxW,
                            bbxX,
                            offsetY,
                            coverage
                        );
                    }

                    inBitmap = false;
                    inChar = false;
                    coverage = null;
                    continue;
                }

                if (coverage is not null && bitmapRow < bbxH)
                {
                    DecodeBdfHexRow(line, bbxW, coverage, bitmapRow * bbxW);
                    bitmapRow++;
                }

                continue;
            }

            if (line.StartsWith("FONTBOUNDINGBOX ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 5 && int.TryParse(parts[2], CultureInfo.InvariantCulture, out var fh))
                    fontHeight = fh;
            }
            else if (line.StartsWith("FONT_ASCENT ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[1], CultureInfo.InvariantCulture, out var asc))
                    fontAscent = asc;
            }
            else if (line.StartsWith("FONT_DESCENT ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[1], CultureInfo.InvariantCulture, out var desc))
                    fontDescent = desc;
            }
            else if (line.StartsWith("STARTCHAR", StringComparison.OrdinalIgnoreCase))
            {
                inChar = true;
                encoding = -1;
                dwidthX = 0;
                bbxW = bbxH = bbxX = bbxY = 0;
            }
            else if (inChar && line.StartsWith("ENCODING ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                    int.TryParse(parts[1], CultureInfo.InvariantCulture, out encoding);
            }
            else if (inChar && line.StartsWith("DWIDTH ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                    int.TryParse(parts[1], CultureInfo.InvariantCulture, out dwidthX);
            }
            else if (inChar && line.StartsWith("BBX ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 5)
                {
                    int.TryParse(parts[1], CultureInfo.InvariantCulture, out bbxW);
                    int.TryParse(parts[2], CultureInfo.InvariantCulture, out bbxH);
                    int.TryParse(parts[3], CultureInfo.InvariantCulture, out bbxX);
                    int.TryParse(parts[4], CultureInfo.InvariantCulture, out bbxY);
                }
            }
            else if (inChar && line.Equals("BITMAP", StringComparison.OrdinalIgnoreCase))
            {
                inBitmap = true;
                bitmapRow = 0;
                coverage = bbxW > 0 && bbxH > 0 ? new byte[bbxW * bbxH] : [];
            }
        }

        var resolvedAscent = fontAscent >= 0 ? fontAscent : Math.Max(1, fontHeight);
        var resolvedLineHeight =
            fontAscent >= 0 && fontDescent >= 0 && fontAscent + fontDescent > 0
                ? fontAscent + fontDescent
                : Math.Max(1, fontHeight);

        return new BitmapFont(resolvedLineHeight, resolvedAscent, glyphs);
    }

    /// <summary>
    /// Slices a monospace sprite-sheet grid <see cref="Image"/> into glyphs starting at <paramref name="firstCodePoint"/>.
    /// Uses pixel alpha for coverage when the atlas has transparency, otherwise luminance.
    /// </summary>
    public static BitmapFont FromGridImage(
        Image atlas,
        int cellWidth,
        int cellHeight,
        int firstCodePoint = 32,
        int columns = 0
    )
    {
        ArgumentNullException.ThrowIfNull(atlas);
        if (cellWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellWidth));
        if (cellHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellHeight));

        var cols = columns > 0 ? columns : atlas.Width / cellWidth;
        var rows = atlas.Height / cellHeight;
        if (cols <= 0 || rows <= 0)
            throw new ArgumentException("Atlas is smaller than a single glyph cell.", nameof(atlas));

        // Detect whether the atlas uses alpha transparency; if fully opaque, fall back to luminance.
        var hasTransparency = false;
        for (var y = 0; y < atlas.Height && !hasTransparency; y++)
        {
            var row = atlas.GetRowSpan(y);
            for (var x = 0; x < atlas.Width; x++)
            {
                if (row[x].A < 255)
                {
                    hasTransparency = true;
                    break;
                }
            }
        }

        var glyphs = new Dictionary<int, BitmapGlyph>(cols * rows);
        var codePoint = firstCodePoint;

        for (var gr = 0; gr < rows; gr++)
        {
            for (var gc = 0; gc < cols; gc++)
            {
                var cov = new byte[cellWidth * cellHeight];
                var baseX = gc * cellWidth;
                var baseY = gr * cellHeight;
                for (var y = 0; y < cellHeight; y++)
                {
                    var row = atlas.GetRowSpan(baseY + y);
                    var dstRow = y * cellWidth;
                    for (var x = 0; x < cellWidth; x++)
                    {
                        var p = row[baseX + x];
                        cov[dstRow + x] = hasTransparency
                            ? p.A
                            : (byte)((p.R * 77 + p.G * 150 + p.B * 29) >> 8);
                    }
                }

                glyphs[codePoint++] = new BitmapGlyph(
                    cellWidth,
                    cellHeight,
                    cellWidth,
                    0,
                    0,
                    cov
                );
            }
        }

        return new BitmapFont(cellHeight, cellHeight, glyphs);
    }

    private static void DecodeBdfHexRow(string hex, int width, byte[] dst, int offset)
    {
        var bitIndex = 0;
        for (var i = 0; i < hex.Length && bitIndex < width; i++)
        {
            var nibble = HexValue(hex[i]);
            if (nibble < 0)
                continue;
            for (var b = 3; b >= 0 && bitIndex < width; b--)
            {
                dst[offset + bitIndex] = ((nibble >> b) & 1) != 0 ? (byte)255 : (byte)0;
                bitIndex++;
            }
        }
    }

    private static int HexValue(char c) =>
        c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'a' and <= 'f' => c - 'a' + 10,
            >= 'A' and <= 'F' => c - 'A' + 10,
            _ => -1,
        };
}
