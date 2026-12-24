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
using ChromaFx.Processing.Filters.Normalization;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class ToneTests
{
    private static Image MakeRamp()
    {
        var img = new Image(256, 4);
        for (var y = 0; y < 4; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < 256; x++)
                row[x] = new Color((byte)x, (byte)(255 - x), (byte)((x * 7) & 255), 255);
        }

        return img;
    }

    private static int MaxChannelDiff(Image a, Image b)
    {
        var max = 0;
        for (var y = 0; y < a.Height; y++)
        {
            var ra = a.GetRowSpan(y);
            var rb = b.GetRowSpan(y);
            for (var x = 0; x < a.Width; x++)
            {
                max = Math.Max(max, Math.Abs(ra[x].R - rb[x].R));
                max = Math.Max(max, Math.Abs(ra[x].G - rb[x].G));
                max = Math.Max(max, Math.Abs(ra[x].B - rb[x].B));
            }
        }

        return max;
    }

    [Fact]
    public void ChannelCurves_NullCurvesAreIdentity()
    {
        var src = MakeRamp();
        var dst = src.Clone(ctx => ctx.ChannelCurves(), TestContext.Current.CancellationToken);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(src, dst));
    }

    [Fact]
    public void ChannelCurves_InvertsOnlyTheTargetChannel()
    {
        var img = new Image(1, 1);
        img.GetRowSpan(0)[0] = new Color(40, 80, 120, 255);
        img.Mutate(ctx => ctx.ChannelCurves(red: [(0f, 1f), (1f, 0f)]));
        Assert.Equal(new Color(215, 80, 120, 255), img.GetRowSpan(0)[0]);
    }

    [Fact]
    public void Lut3D_IdentityRoundTrips()
    {
        var src = MakeRamp();
        var dst = src.Clone(ctx => ctx.Lut3D(Lut3D.Identity(17)), TestContext.Current.CancellationToken);
        Assert.True(MaxChannelDiff(src, dst) <= 1);
    }

    [Fact]
    public void Lut3D_ParsesCubeAndInverts()
    {
        const string cube = """
            # inverted 2x2x2
            TITLE "Invert"
            LUT_3D_SIZE 2
            1 1 1
            0 1 1
            1 0 1
            0 0 1
            1 1 0
            0 1 0
            1 0 0
            0 0 0
            """;

        var lut = Lut3D.FromCube(cube);
        Assert.Equal(2, lut.Size);
        Assert.Equal("Invert", lut.Title);

        var img = new Image(1, 1);
        img.GetRowSpan(0)[0] = new Color(10, 100, 250, 77);
        img.Mutate(ctx => ctx.Lut3D(lut));
        Assert.Equal(new Color(245, 155, 5, 77), img.GetRowSpan(0)[0]);
    }

    [Theory]
    [InlineData("LUT_3D_SIZE 2\n0 0 0\n")]
    [InlineData("0 0 0\nLUT_3D_SIZE 2\n")]
    [InlineData("LUT_3D_SIZE 999\n")]
    [InlineData("LUT_1D_SIZE 16\n")]
    [InlineData("TITLE \"empty\"\n")]
    public void Lut3D_RejectsMalformedCubes(string cube)
    {
        Assert.Throws<FormatException>(() => Lut3D.FromCube(cube));
    }

    [Fact]
    public void Lut3D_AmountBlendsTowardOriginal()
    {
        var invert = Lut3D.FromCube("LUT_3D_SIZE 2\n1 1 1\n0 1 1\n1 0 1\n0 0 1\n1 1 0\n0 1 0\n1 0 0\n0 0 0\n");
        var img = new Image(1, 1);
        img.GetRowSpan(0)[0] = new Color(0, 0, 0, 255);
        img.Mutate(ctx => ctx.Lut3D(invert, 0.5f));
        Assert.InRange((int)img.GetRowSpan(0)[0].R, 126, 129);
    }

    [Fact]
    public void Exposure_OneStopBrightensAndZeroIsIdentity()
    {
        var src = MakeRamp();
        var same = src.Clone(ctx => ctx.Exposure(0f), TestContext.Current.CancellationToken);
        Assert.True(MaxChannelDiff(src, same) <= 1);

        var img = new Image(1, 1);
        img.GetRowSpan(0)[0] = new Color(100, 100, 100, 255);
        img.Mutate(ctx => ctx.Exposure(1f));
        // sRGB 100 → linear ×2 → sRGB ≈ 137
        Assert.InRange((int)img.GetRowSpan(0)[0].R, 135, 139);
    }

    [Fact]
    public void Exposure_SoftClipKeepsHighlightSeparation()
    {
        var hard = new Image(2, 1);
        hard.GetRowSpan(0)[0] = new Color(200, 200, 200, 255);
        hard.GetRowSpan(0)[1] = new Color(230, 230, 230, 255);
        var soft = hard.Clone();

        hard.Mutate(ctx => ctx.Exposure(1f));
        soft.Mutate(ctx => ctx.Exposure(1f, softClipKnee: 0.6f));

        Assert.Equal(hard.GetRowSpan(0)[0].R, hard.GetRowSpan(0)[1].R);
        Assert.True(soft.GetRowSpan(0)[0].R < soft.GetRowSpan(0)[1].R);
    }

    [Fact]
    public void SoftClip_LeavesValuesBelowKneeAndCompressesWhite()
    {
        var img = new Image(2, 1);
        img.GetRowSpan(0)[0] = new Color(100, 100, 100, 255);
        img.GetRowSpan(0)[1] = Color.White;
        img.Mutate(ctx => ctx.SoftClip(0.75f));

        Assert.Equal(100, img.GetRowSpan(0)[0].R);
        Assert.InRange((int)img.GetRowSpan(0)[1].R, 238, 241);
    }
}
