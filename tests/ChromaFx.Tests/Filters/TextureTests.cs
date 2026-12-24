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

using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Filters.Resampling;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class TextureTests
{
    private static Image Gray(int w, int h, byte v, byte a = 255)
    {
        var img = new Image(w, h);
        img.Fill(new Color(v, v, v, a));
        return img;
    }

    private static Image Ramp(int w, int h)
    {
        var img = new Image(w, h);
        for (var y = 0; y < h; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < w; x++)
            {
                var v = (byte)(x * 255 / Math.Max(1, w - 1));
                row[x] = new Color(v, v, v, 255);
            }
        }

        return img;
    }

    public static TheoryData<string> SeededTextures => ["dust", "paper", "toner"];

    private static IFilter Create(string kind, int? seed) =>
        kind switch
        {
            "dust" => new DustAndScratches(1f, 1f, seed),
            "paper" => new PaperTexture(1f, seed: seed),
            _ => new Toner(seed: seed),
        };

    [Theory]
    [MemberData(nameof(SeededTextures))]
    public void Textures_SameSeedIsDeterministicAndDifferentSeedDiffers(string kind)
    {
        Image Run(int seed) => kind == "toner" ? Ramp(160, 120).Clone(ctx => ctx.Apply(Create(kind, seed))) : Gray(160, 120, 128).Clone(ctx => ctx.Apply(Create(kind, seed)));

        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(Run(5), Run(5)));
        Assert.NotEqual(0, ImageSimilarity.CountDifferingPixels(Run(5), Run(6)));

        var info = (IFilterInfo)Create(kind, 5);
        Assert.True(info.UsesSeed);
        Assert.True(info.IsDeterministic);
        Assert.False(((IFilterInfo)Create(kind, null)).IsDeterministic);
    }

    [Theory]
    [MemberData(nameof(SeededTextures))]
    public void Textures_PreserveAlpha(string kind)
    {
        var img = Gray(64, 48, 128, a: 77);
        img.Mutate(ctx => ctx.Apply(Create(kind, 3)));
        for (var y = 0; y < img.Height; y++)
        foreach (var p in img.GetRowSpan(y))
            Assert.Equal(77, p.A);
    }

    [Theory]
    [MemberData(nameof(SeededTextures))]
    public void Textures_AreResolutionIndependent(string kind)
    {
        var small = Ramp(200, 150).Clone(ctx => ctx.Apply(Create(kind, 11)), TestContext.Current.CancellationToken);
        var large = Ramp(800, 600).Clone(ctx => ctx.Apply(Create(kind, 11)), TestContext.Current.CancellationToken);
        var downsized = large.Clone(ctx => ctx.Resize(200, 150, ResamplingFilter.Bilinear), TestContext.Current.CancellationToken);
        var mae = ImageSimilarity.MeanAbsDiff(small, downsized);
        Assert.True(mae < 8, $"{kind} MAE {mae}");
    }

    [Fact]
    public void DustAndScratches_ZeroIsIdentityAndDustDarkens()
    {
        var src = Gray(200, 150, 200);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(src, src.Clone(ctx => ctx.DustAndScratches(0f, 0f, 1), TestContext.Current.CancellationToken)));

        var dusty = src.Clone(ctx => ctx.DustAndScratches(1f, 0f, 1), TestContext.Current.CancellationToken);
        var darker = 0;
        for (var y = 0; y < dusty.Height; y++)
        foreach (var p in dusty.GetRowSpan(y))
            if (p.R < 190)
                darker++;
        Assert.InRange(darker, 20, 200 * 150 / 10);
    }

    [Fact]
    public void PaperTexture_ZeroIsIdentityAndFullTints()
    {
        var src = Gray(64, 64, 255);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(src, src.Clone(ctx => ctx.PaperTexture(0f, seed: 1), TestContext.Current.CancellationToken)));

        var paper = src.Clone(ctx => ctx.PaperTexture(1f, seed: 1), TestContext.Current.CancellationToken);
        var p = paper[32, 32];
        Assert.True(p.R > p.B, "paper should be warm");
        Assert.True(p.R < 255);
    }

    [Fact]
    public void Toner_ThresholdsToInkAndPaper()
    {
        var img = Ramp(256, 8).Clone(ctx => ctx.Toner(speckle: 0f, seed: 2), TestContext.Current.CancellationToken);
        var ink = new Color(24, 22, 20, 255);
        var paper = new Color(238, 235, 226, 255);
        Assert.Equal(ink, img[2, 4]);
        Assert.Equal(paper, img[253, 4]);
    }
}
