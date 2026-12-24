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

public class GradientTests
{
    private static Image Solid(int w, int h, Color c)
    {
        var img = new Image(w, h);
        img.Fill(c);
        return img;
    }

    [Fact]
    public void ColorGradient_EvaluatesStopsAndClamps()
    {
        var g = new ColorGradient(
            new GradientStop(1f, Color.White),
            new GradientStop(0f, Color.Black),
            new GradientStop(0.5f, new Color(255, 0, 0, 255))
        );

        Assert.Equal(Color.Black, g.Evaluate(-1f));
        Assert.Equal(new Color(255, 0, 0, 255), g.Evaluate(0.5f));
        Assert.Equal(Color.White, g.Evaluate(2f));
        Assert.Equal(new Color(128, 0, 0, 255), g.Evaluate(0.25f));
    }

    [Fact]
    public void ColorGradient_RequiresAStop()
    {
        Assert.Throws<ArgumentException>(() => new ColorGradient());
    }

    [Fact]
    public void LinearGradient_HorizontalRunsBlackToWhite()
    {
        var img = Solid(64, 8, Color.Red).Clone(ctx =>
            ctx.LinearGradient(new ColorGradient(Color.Black, Color.White)), TestContext.Current.CancellationToken
        );

        Assert.Equal(Color.Black, img.GetRowSpan(4)[0]);
        Assert.Equal(Color.White, img.GetRowSpan(4)[63]);
        Assert.True(img.GetRowSpan(4)[20].R < img.GetRowSpan(4)[40].R);
    }

    [Fact]
    public void LinearGradient_IsSizeIndependent()
    {
        var gradient = new ColorGradient(Color.Black, Color.White);
        var small = Solid(32, 32, Color.Red).Clone(ctx => ctx.LinearGradient(gradient, 0f, 0f, 1f, 1f), TestContext.Current.CancellationToken);
        var large = Solid(128, 128, Color.Red).Clone(ctx => ctx.LinearGradient(gradient, 0f, 0f, 1f, 1f), TestContext.Current.CancellationToken);

        var a = small.GetRowSpan(16)[16];
        var b = large.GetRowSpan(64)[64];
        Assert.InRange(Math.Abs(a.R - b.R), 0, 6);
    }

    [Fact]
    public void RadialGradient_CentreAndCornerMatchStops()
    {
        var img = Solid(33, 33, Color.Red).Clone(ctx =>
            ctx.RadialGradient(new ColorGradient(Color.White, Color.Black)), TestContext.Current.CancellationToken
        );

        Assert.Equal(Color.White, img.GetRowSpan(16)[16]);
        Assert.Equal(Color.Black, img.GetRowSpan(0)[0]);
    }

    [Fact]
    public void Gradients_TransparentStopsLeavePixelsUnchanged()
    {
        var clear = new Color(0, 0, 0, 0);
        var src = Solid(16, 16, Color.Red);
        var img = src.Clone(ctx => ctx.LinearGradient(new ColorGradient(clear, clear)), TestContext.Current.CancellationToken);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(src, img));
    }

    [Fact]
    public void GradientMap_MapsLumaAndPreservesAlpha()
    {
        var img = new Image(2, 1);
        img.GetRowSpan(0)[0] = new Color(0, 0, 0, 200);
        img.GetRowSpan(0)[1] = new Color(255, 255, 255, 100);

        var blue = new Color(0, 0, 255, 255);
        var yellow = new Color(255, 255, 0, 255);
        img.Mutate(ctx => ctx.GradientMap(new ColorGradient(blue, yellow)));

        Assert.Equal(new Color(0, 0, 255, 200), img.GetRowSpan(0)[0]);
        Assert.Equal(new Color(255, 255, 0, 100), img.GetRowSpan(0)[1]);
    }
}
