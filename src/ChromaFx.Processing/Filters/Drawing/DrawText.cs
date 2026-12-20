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
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Drawing;

/// <summary>
/// Draws text onto an image using a <see cref="BitmapFont"/> with integer scaling and alpha compositing.
/// </summary>
public sealed class DrawText : IFilter, IFilterInfo
{
    /// <summary>
    /// Creates a bitmap text drawing filter.
    /// </summary>
    public DrawText(
        string text,
        BitmapFont font,
        int x,
        int y,
        Color color,
        int scale = 1,
        int letterSpacing = 0
    )
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(font);
        Text = text;
        Font = font;
        X = x;
        Y = y;
        Color = color;
        Scale = Math.Max(1, scale);
        LetterSpacing = letterSpacing;
    }

    /// <summary>Text to render.</summary>
    public string Text { get; }

    /// <summary>Bitmap font used to render glyphs.</summary>
    public BitmapFont Font { get; }

    /// <summary>Top-left X coordinate in pixels.</summary>
    public int X { get; }

    /// <summary>Top-left Y coordinate in pixels.</summary>
    public int Y { get; }

    /// <summary>Text foreground color (alpha is honored).</summary>
    public Color Color { get; }

    /// <summary>Integer pixel scale factor (≥ 1).</summary>
    public int Scale { get; }

    /// <summary>Extra horizontal spacing between glyphs in unscaled font pixels.</summary>
    public int LetterSpacing { get; }

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || Text.Length == 0 || Color.A == 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        var cursorX = X;
        var cursorY = Y;

        for (var i = 0; i < Text.Length; i++)
        {
            var ch = Text[i];
            if (ch == '\r')
                continue;
            if (ch == '\n')
            {
                cursorX = X;
                cursorY += Font.LineHeight * Scale;
                continue;
            }

            if (!Font.TryGetGlyph(ch, out var glyph) && !Font.TryGetGlyph('?', out glyph))
                continue;

            BlitGlyph(image, targetLocation, glyph, cursorX, cursorY);
            cursorX += (glyph.AdvanceX + LetterSpacing) * Scale;
        }

        return image;
    }

    private void BlitGlyph(
        Image image,
        Rectangle clip,
        BitmapGlyph glyph,
        int cursorX,
        int cursorY
    )
    {
        if (glyph.Width <= 0 || glyph.Height <= 0 || glyph.Coverage.Length == 0)
            return;

        var originX = cursorX + glyph.OffsetX * Scale;
        var originY = cursorY + glyph.OffsetY * Scale;

        for (var gy = 0; gy < glyph.Height; gy++)
        {
            var covRow = gy * glyph.Width;
            for (var sy = 0; sy < Scale; sy++)
            {
                var dy = originY + gy * Scale + sy;
                if (dy < clip.MinY || dy >= clip.MaxY)
                    continue;

                var dstRow = image.GetRowSpan(dy);
                for (var gx = 0; gx < glyph.Width; gx++)
                {
                    var cov = glyph.Coverage[covRow + gx];
                    if (cov == 0)
                        continue;

                    var alpha = (Color.A * cov + 127) / 255;
                    if (alpha == 0)
                        continue;

                    for (var sx = 0; sx < Scale; sx++)
                    {
                        var dx = originX + gx * Scale + sx;
                        if (dx < clip.Left || dx >= clip.Right)
                            continue;

                        ref var dst = ref dstRow[dx];
                        if (alpha == 255)
                        {
                            dst = new Color(Color.R, Color.G, Color.B, 255);
                        }
                        else
                        {
                            var inv = 255 - alpha;
                            dst = new Color(
                                (byte)((Color.R * alpha + dst.R * inv + 127) / 255),
                                (byte)((Color.G * alpha + dst.G * inv + 127) / 255),
                                (byte)((Color.B * alpha + dst.B * inv + 127) / 255),
                                (byte)Math.Min(255, alpha + (dst.A * inv + 127) / 255)
                            );
                        }
                    }
                }
            }
        }
    }
}
