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
using ChromaFx.Processing.Filters;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Filters.Smoothing;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class DistortionNoiseTests
{
    private static Image Checker(int w = 32, int h = 32, int cell = 4)
    {
        var img = new Image(w, h);
        for (var y = 0; y < h; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < w; x++)
                row[x] = ((x / cell) + (y / cell)) % 2 == 0 ? Color.White : Color.Black;
        }

        return img;
    }

    private static Image Gray(int w, int h, byte v)
    {
        var img = new Image(w, h);
        img.Fill(new Color(v, v, v, 255));
        return img;
    }

    [Fact]
    public void LensDistortion_BarrelFillsCornersWithBorderAndPincushionDoesNot()
    {
        var red = new Color(255, 0, 0, 255);
        var barrel = Checker().Clone(ctx => ctx.LensDistortion(0.3f, red), TestContext.Current.CancellationToken);
        var pincushion = Checker().Clone(ctx => ctx.LensDistortion(-0.3f, red), TestContext.Current.CancellationToken);

        Assert.Equal(red, barrel.GetRowSpan(0)[0]);
        Assert.NotEqual(red, pincushion.GetRowSpan(0)[0]);
    }

    [Fact]
    public void LensDistortion_ZeroIsIdentity()
    {
        var src = Checker();
        var dst = src.Clone(ctx => ctx.LensDistortion(0f), TestContext.Current.CancellationToken);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(src, dst));
    }

    [Fact]
    public void RowShift_ShiftsRowsAndWraps()
    {
        var img = new Image(8, 1);
        for (var x = 0; x < 8; x++)
            img.GetRowSpan(0)[x] = new Color((byte)(x * 10), 0, 0, 255);

        // phase π/2 → sin = 1 on row 0 → shift right by amplitude.
        var wrapped = img.Clone(ctx => ctx.RowShift(amplitude: 2f, phase: MathF.PI / 2f, wrap: true), TestContext.Current.CancellationToken);
        Assert.Equal(60, wrapped.GetRowSpan(0)[0].R);
        Assert.Equal(0, wrapped.GetRowSpan(0)[2].R);

        var clamped = img.Clone(ctx => ctx.RowShift(amplitude: 2f, phase: MathF.PI / 2f), TestContext.Current.CancellationToken);
        Assert.Equal(0, clamped.GetRowSpan(0)[0].R);
        Assert.Equal(0, clamped.GetRowSpan(0)[1].R);
    }

    [Fact]
    public void RowShift_SeededJitterIsDeterministic()
    {
        var a = Checker().Clone(ctx => ctx.RowShift(amplitude: 0f, jitter: 5f, seed: 7), TestContext.Current.CancellationToken);
        var b = Checker().Clone(ctx => ctx.RowShift(amplitude: 0f, jitter: 5f, seed: 7), TestContext.Current.CancellationToken);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(a, b));

        IFilterInfo info = new RowShift(jitter: 5f);
        Assert.True(info.UsesSeed);
        Assert.False(info.IsDeterministic);
    }

    [Fact]
    public void DisplacementMap_NeutralMapIsIdentityAndOffsetShifts()
    {
        var src = Checker();
        var neutral = src.Clone(ctx => ctx.DisplacementMap(Gray(4, 4, 128), 8f, 8f), TestContext.Current.CancellationToken);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(src, neutral));

        var right = new Image(4, 4);
        right.Fill(new Color(255, 128, 128, 255));
        var shifted = src.Clone(ctx => ctx.DisplacementMap(right, 4f, 0f), TestContext.Current.CancellationToken);
        // Each pixel samples 4 px to its right: checker cell flips.
        Assert.Equal(src.GetRowSpan(0)[4], shifted.GetRowSpan(0)[0]);
    }

    [Fact]
    public void Bilateral_SmoothsNoiseButKeepsHardEdge()
    {
        var img = new Image(32, 16);
        for (var y = 0; y < 16; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < 32; x++)
            {
                var baseV = x < 16 ? 40 : 210;
                var jitter = ((x * 7 + y * 13) % 5) - 2;
                row[x] = new Color((byte)(baseV + jitter * 3), (byte)(baseV + jitter * 3), (byte)(baseV + jitter * 3), 255);
            }
        }

        var smooth = img.Clone(ctx => ctx.Bilateral(radius: 3, sigmaSpatial: 2f, sigmaRange: 0.1f), TestContext.Current.CancellationToken);

        // Edge survives.
        Assert.True(smooth.GetRowSpan(8)[15].R < 60);
        Assert.True(smooth.GetRowSpan(8)[16].R > 190);

        // Flat region variance drops.
        int Spread(Image i) => i.GetRowSpan(8)[4].R - i.GetRowSpan(8)[6].R;
        Assert.True(Math.Abs(Spread(smooth)) <= Math.Abs(Spread(img)));
    }

    [Fact]
    public void SaltAndPepper_AffectsRoughlyTheRequestedFractionAndIsSeeded()
    {
        var src = Gray(100, 100, 128);
        var a = src.Clone(ctx => ctx.SaltAndPepper(0.1f, seed: 3), TestContext.Current.CancellationToken);
        var b = src.Clone(ctx => ctx.SaltAndPepper(0.1f, seed: 3), TestContext.Current.CancellationToken);

        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(a, b));
        var changed = ImageSimilarity.CountDifferingPixels(src, a);
        Assert.InRange(changed, 700, 1300);
    }

    [Fact]
    public void LumaNoise_StrongerInShadowsAndSeeded()
    {
        var dark = Gray(64, 64, 30);
        var bright = Gray(64, 64, 225);
        var darkNoisy = dark.Clone(ctx => ctx.LumaNoise(0.08f, shadows: 1f, highlights: 0.1f, seed: 5), TestContext.Current.CancellationToken);
        var brightNoisy = bright.Clone(ctx => ctx.LumaNoise(0.08f, shadows: 1f, highlights: 0.1f, seed: 5), TestContext.Current.CancellationToken);
        var again = dark.Clone(ctx => ctx.LumaNoise(0.08f, shadows: 1f, highlights: 0.1f, seed: 5), TestContext.Current.CancellationToken);

        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(darkNoisy, again));
        Assert.True(ImageSimilarity.Mse(dark, darkNoisy) > ImageSimilarity.Mse(bright, brightNoisy) * 4);
    }
}
