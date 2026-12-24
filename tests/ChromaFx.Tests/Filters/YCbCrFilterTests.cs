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
using ChromaFx.Processing.Filters.Effects;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class YCbCrFilterTests
{
    private static Image MakeColorBars(int w = 17, int h = 15)
    {
        var img = new Image(w, h);
        for (var y = 0; y < h; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < w; x++)
                row[x] = x < w / 2 ? new Color(220, 40, 40, 255) : new Color(40, 40, 220, 255);
        }

        return img;
    }

    [Fact]
    public void ChromaBleed_SmearsColorAcrossBoundary()
    {
        var src = MakeColorBars();
        var dst = src.Clone(ctx => ctx.ChromaBleed(radius: 3, amount: 1f), TestContext.Current.CancellationToken);
        Assert.True(ImageSimilarity.CountDifferingPixels(src, dst) > 0);
    }

    [Fact]
    public void ChromaNoise_SeededIsDeterministic()
    {
        var src = MakeColorBars();
        var a = src.Clone(ctx => ctx.ChromaNoise(amount: 0.25f, seed: 42), TestContext.Current.CancellationToken);
        var b = src.Clone(ctx => ctx.ChromaNoise(amount: 0.25f, seed: 42), TestContext.Current.CancellationToken);
        var c = src.Clone(ctx => ctx.ChromaNoise(amount: 0.25f, seed: 99), TestContext.Current.CancellationToken);

        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(a, b));
        Assert.True(ImageSimilarity.CountDifferingPixels(a, c) > 0);
    }

    [Fact]
    public void LumaSharpen_IncreasesEdgeContrast()
    {
        var img = new Image(16, 16);
        for (var y = 0; y < 16; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < 16; x++)
                row[x] = x < 8 ? new Color(80, 80, 80, 255) : new Color(180, 180, 180, 255);
        }

        var sharp = img.Clone(ctx => ctx.LumaSharpen(amount: 1f, radius: 1), TestContext.Current.CancellationToken);
        Assert.True(sharp.GetRowSpan(8)[8].R > img.GetRowSpan(8)[8].R);
        Assert.True(sharp.GetRowSpan(8)[7].R < img.GetRowSpan(8)[7].R);
    }

    [Theory]
    [InlineData(ChromaSubsamplingMode.Ratio420)]
    [InlineData(ChromaSubsamplingMode.Ratio422)]
    [InlineData(ChromaSubsamplingMode.Ratio411)]
    public void ChromaSubsample_HandlesOddDimensions(ChromaSubsamplingMode mode)
    {
        var src = new Image(17, 15);
        for (var y = 0; y < 15; y++)
        {
            var row = src.GetRowSpan(y);
            for (var x = 0; x < 17; x++)
                row[x] = (x & 1) == 0 ? new Color(220, 40, 40, 255) : new Color(40, 40, 220, 255);
        }

        var dst = src.Clone(ctx => ctx.ChromaSubsample(mode), TestContext.Current.CancellationToken);
        Assert.Equal(17, dst.Width);
        Assert.Equal(15, dst.Height);
        Assert.True(ImageSimilarity.CountDifferingPixels(src, dst) > 0);
    }
}
