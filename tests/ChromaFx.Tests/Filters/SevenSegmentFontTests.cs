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

using ChromaFx.Processing.Filters.Drawing;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class SevenSegmentFontTests
{
    private static readonly Color Orange = new(255, 140, 26, 255);

    private static Image Black(int w, int h)
    {
        var img = new Image(w, h);
        img.Fill(new Color(0, 0, 0, 255));
        return img;
    }

    private static int LitPixels(Image img, int x0, int y0, int x1, int y1, byte threshold = 100)
    {
        var count = 0;
        for (var y = Math.Max(0, y0); y < Math.Min(img.Height, y1); y++)
        for (var x = Math.Max(0, x0); x < Math.Min(img.Width, x1); x++)
            if (img[x, y].R > threshold)
                count++;
        return count;
    }

    [Fact]
    public void DrawSevenSegment_DrawsInsideMeasuredBoxOnly()
    {
        const string text = "'98 12 11";
        var (w, h) = DrawSevenSegment.Measure(text, 20);
        Assert.Equal(20, h);
        Assert.True(w > 80);

        var img = Black(200, 60).Clone(ctx => ctx.DrawSevenSegment(text, 10, 20, 20, Orange), TestContext.Current.CancellationToken);
        var inside = LitPixels(img, 10, 20, 10 + w, 40);
        Assert.True(inside > 100, $"inside {inside}");
        Assert.Equal(inside, LitPixels(img, 0, 0, 200, 60));

        var brightest = img[0, 0];
        for (var y = 20; y < 40; y++)
        for (var x = 10; x < 10 + w; x++)
            if (img[x, y].R > brightest.R)
                brightest = img[x, y];
        Assert.True(brightest.R > 200 && brightest.G > 80 && brightest.B < 120);
    }

    [Fact]
    public void DrawSevenSegment_EightLightsMoreThanOne()
    {
        var eight = Black(40, 40).Clone(ctx => ctx.DrawSevenSegment("8", 5, 5, 24, Orange, skew: 0f), TestContext.Current.CancellationToken);
        var one = Black(40, 40).Clone(ctx => ctx.DrawSevenSegment("1", 5, 5, 24, Orange, skew: 0f), TestContext.Current.CancellationToken);
        Assert.True(LitPixels(eight, 0, 0, 40, 40) > 2 * LitPixels(one, 0, 0, 40, 40));
    }

    [Fact]
    public void DrawSevenSegment_GlowSpreadsBeyondSegmentsAndIsDeterministic()
    {
        var plain = Black(80, 60).Clone(ctx => ctx.DrawSevenSegment("0", 30, 15, 24, Orange), TestContext.Current.CancellationToken);
        var glowing = Black(80, 60).Clone(ctx => ctx.DrawSevenSegment("0", 30, 15, 24, Orange, glow: 1f), TestContext.Current.CancellationToken);
        var again = Black(80, 60).Clone(ctx => ctx.DrawSevenSegment("0", 30, 15, 24, Orange, glow: 1f), TestContext.Current.CancellationToken);
        Assert.True(LitPixels(glowing, 0, 0, 80, 60, 10) > LitPixels(plain, 0, 0, 80, 60, 10));
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(glowing, again));
    }

    [Fact]
    public void DrawSevenSegment_UnsupportedCharactersDrawNothing()
    {
        var img = Black(60, 40).Clone(ctx => ctx.DrawSevenSegment("XYZ", 5, 5, 20, Orange), TestContext.Current.CancellationToken);
        Assert.Equal(0, LitPixels(img, 0, 0, 60, 40, 0));
    }

    [Fact]
    public void Classic8x8_CoversPrintableAsciiWithExpectedGlyph()
    {
        var font = BitmapFonts.Classic8x8;
        Assert.Same(font, BitmapFonts.Classic8x8);
        Assert.Equal(8, font.LineHeight);
        Assert.Equal(95, font.Glyphs.Count);
        Assert.True(font.TryGetGlyph('A', out var a));

        // 'A' row 0 is 0x0C: pixels 2 and 3 set (bit 0 = leftmost).
        Assert.Equal(0, a.Coverage[1]);
        Assert.Equal(255, a.Coverage[2]);
        Assert.Equal(255, a.Coverage[3]);
        Assert.Equal(0, a.Coverage[4]);
        Assert.Equal((16, 8), font.Measure("Hi"));
    }

    [Fact]
    public void Classic8x8_DrawsWithDrawText()
    {
        var img = Black(64, 16).Clone(ctx => ctx.DrawText("OK", BitmapFonts.Classic8x8, 2, 2, Color.White, scale: 2), TestContext.Current.CancellationToken);
        Assert.True(LitPixels(img, 0, 0, 64, 16) > 30);
    }

    [Fact]
    public void SevenSegmentFont_WorksWithDrawText()
    {
        var font = BitmapFonts.SevenSegment(16, skew: 0.1f);
        Assert.True(font.TryGetGlyph('7', out _));
        Assert.True(font.TryGetGlyph('F', out _));
        Assert.False(font.TryGetGlyph('X', out _));

        var img = Black(80, 24).Clone(ctx => ctx.DrawText("12:34", font, 2, 4, Orange), TestContext.Current.CancellationToken);
        Assert.True(LitPixels(img, 0, 0, 80, 24) > 60);
    }
}
