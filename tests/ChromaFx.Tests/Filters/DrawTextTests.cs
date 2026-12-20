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
using ChromaFx.Processing;
using ChromaFx.Processing.Filters.Drawing;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class DrawTextTests
{
    private const string MiniBdf = """
        STARTFONT 2.1
        FONT -Mini-Fixed-Medium-R-Normal--5-50-75-75-C-40-ISO8859-1
        FONTBOUNDINGBOX 4 5 0 0
        STARTPROPERTIES 2
        FONT_ASCENT 5
        FONT_DESCENT 0
        ENDPROPERTIES
        CHARS 2
        STARTCHAR A
        ENCODING 65
        DWIDTH 4 0
        BBX 3 5 0 0
        BITMAP
        40
        A0
        E0
        A0
        A0
        ENDCHAR
        STARTCHAR B
        ENCODING 66
        DWIDTH 4 0
        BBX 3 5 0 0
        BITMAP
        C0
        A0
        C0
        A0
        C0
        ENDCHAR
        ENDFONT
        """;

    [Fact]
    public void FromBdf_ParsesGlyphsAndMeasures()
    {
        var font = BitmapFont.FromBdf(MiniBdf);
        Assert.Equal(5, font.LineHeight);
        Assert.True(font.TryGetGlyph('A', out var glyphA));
        Assert.Equal(3, glyphA.Width);
        Assert.Equal(5, glyphA.Height);
        Assert.Equal(4, glyphA.AdvanceX);

        var (w, h) = font.Measure("AB\nA", scale: 2);
        Assert.Equal(16, w);
        Assert.Equal(20, h);
    }

    [Fact]
    public void DrawText_RendersBdfPixelsAndHandlesClipping()
    {
        var font = BitmapFont.FromBdf(MiniBdf);
        var img = new Image(12, 12);
        img.Fill(Color.Black);
        img.Mutate(ctx => ctx.DrawText("AB", font, 1, 1, Color.White, scale: 1));

        // Top row of 'A' is 0x40 = 010_00000 -> pixel at (1+1, 1+0) = (2, 1) is white
        Assert.Equal(Color.White, img.GetRowSpan(1)[2]);
        Assert.Equal(Color.Black, img.GetRowSpan(1)[1]);

        // Clipping out of bounds should not throw
        img.Mutate(ctx => ctx.DrawText("AB", font, -2, 10, Color.Red, scale: 2));
    }

    [Fact]
    public void FromGridImage_SlicesMonospaceAtlas()
    {
        var atlas = new Image(8, 4);
        atlas.Fill(Color.Black);
        // Cell 0 (codePoint 65 'A'): fill top-left pixel white
        atlas.GetRowSpan(0)[0] = Color.White;
        // Cell 1 (codePoint 66 'B'): fill bottom-right pixel white
        atlas.GetRowSpan(3)[7] = Color.White;

        var font = BitmapFont.FromGridImage(atlas, cellWidth: 4, cellHeight: 4, firstCodePoint: 'A');
        Assert.True(font.TryGetGlyph('A', out var a));
        Assert.True(font.TryGetGlyph('B', out var b));
        Assert.Equal(255, a.Coverage[0]);
        Assert.Equal(0, a.Coverage[15]);
        Assert.Equal(255, b.Coverage[15]);
    }
}
