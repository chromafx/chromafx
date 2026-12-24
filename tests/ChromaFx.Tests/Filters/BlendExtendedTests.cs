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
using ChromaFx.Processing.Filters.Overlays;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class BlendExtendedTests
{
    private static Image Solid(int w, int h, Color c)
    {
        var img = new Image(w, h);
        img.Fill(c);
        return img;
    }

    [Fact]
    public void BlendModes_ChannelMath()
    {
        var baseColor = new Color(100, 150, 200, 255);
        var overlayColor = new Color(180, 100, 50, 255);

        var lighten = Solid(4, 4, baseColor).Clone(ctx => ctx.Apply(new Blend(Solid(4, 4, overlayColor), 1f, BlendMode.Lighten)), TestContext.Current.CancellationToken);
        Assert.Equal(new Color(180, 150, 200, 255), lighten.GetRowSpan(0)[0]);

        var darken = Solid(4, 4, baseColor).Clone(ctx => ctx.Apply(new Blend(Solid(4, 4, overlayColor), 1f, BlendMode.Darken)), TestContext.Current.CancellationToken);
        Assert.Equal(new Color(100, 100, 50, 255), darken.GetRowSpan(0)[0]);

        var add = Solid(4, 4, baseColor).Clone(ctx => ctx.Apply(new Blend(Solid(4, 4, overlayColor), 1f, BlendMode.Add)), TestContext.Current.CancellationToken);
        Assert.Equal(new Color(255, 250, 250, 255), add.GetRowSpan(0)[0]);

        var diff = Solid(4, 4, baseColor).Clone(ctx => ctx.Apply(new Blend(Solid(4, 4, overlayColor), 1f, BlendMode.Difference)), TestContext.Current.CancellationToken);
        Assert.Equal(new Color(80, 50, 150, 255), diff.GetRowSpan(0)[0]);

        // ColorDodge / ColorBurn / HardLight / Color / Luminosity smoke + bounds
        foreach (var mode in new[] { BlendMode.ColorDodge, BlendMode.ColorBurn, BlendMode.HardLight, BlendMode.Color, BlendMode.Luminosity })
        {
            var res = Solid(4, 4, baseColor).Clone(ctx => ctx.Apply(new Blend(Solid(4, 4, overlayColor), 1f, mode)), TestContext.Current.CancellationToken);
            Assert.Equal(255, res.GetRowSpan(0)[0].A);
        }
    }

    [Theory]
    [InlineData(BlendOverlaySizing.Stretch)]
    [InlineData(BlendOverlaySizing.Fit)]
    [InlineData(BlendOverlaySizing.Cover)]
    public void Blend_OverlaySizing_HandlesMismatchedDimensions(BlendOverlaySizing sizing)
    {
        var dst = Solid(16, 12, Color.Black);
        var overlay = Solid(4, 8, Color.Red);
        dst.Mutate(ctx => ctx.Apply(new Blend(overlay, 1f, BlendMode.Normal, sizing: sizing)));

        // Center pixel should be red in all three sizing modes
        Assert.Equal(Color.Red, dst.GetRowSpan(6)[8]);
        // Top-left corner is black only in Fit (letterboxed/pillarboxed), red in Stretch/Cover
        var corner = dst.GetRowSpan(0)[0];
        if (sizing == BlendOverlaySizing.Fit)
            Assert.Equal(Color.Black, corner);
        else
            Assert.Equal(Color.Red, corner);
    }
}
