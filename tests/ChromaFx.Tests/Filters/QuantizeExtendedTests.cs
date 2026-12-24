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
using ChromaFx.Core.Quantization;
using ChromaFx.Processing;
using ChromaFx.Processing.Filters;
using ChromaFx.Retro;
using ChromaFx.Retro.Filters;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class QuantizeExtendedTests
{
    private static Image MakeGradient(int w = 32, int h = 32)
    {
        var img = new Image(w, h);
        for (var y = 0; y < h; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < w; x++)
            {
                row[x] = new Color(
                    (byte)(x * 255 / (w - 1)),
                    (byte)(y * 255 / (h - 1)),
                    (byte)((x + y) * 255 / (w + h - 2)),
                    255
                );
            }
        }

        return img;
    }

    private static void AssertAllPixelsInPalette(Image image, IReadOnlyList<Color> palette)
    {
        var set = new HashSet<uint>(palette.Select(c => c.Packed));
        for (var y = 0; y < image.Height; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 0; x < image.Width; x++)
                Assert.Contains(row[x].Packed, set);
        }
    }

    [Theory]
    [InlineData(DitherMethod.None)]
    [InlineData(DitherMethod.Bayer2x2)]
    [InlineData(DitherMethod.Bayer4x4)]
    [InlineData(DitherMethod.Bayer8x8)]
    [InlineData(DitherMethod.BlueNoise)]
    [InlineData(DitherMethod.FloydSteinberg)]
    [InlineData(DitherMethod.Atkinson)]
    [InlineData(DitherMethod.JarvisJudiceNinke)]
    [InlineData(DitherMethod.Stucki)]
    [InlineData(DitherMethod.Sierra)]
    [InlineData(DitherMethod.SierraLite)]
    public void FixedPalette_AllDitherMethods_SnapToPalette(DitherMethod method)
    {
        var img = MakeGradient().Clone(ctx => ctx.Quantize(Palettes.Green4, method, 0.75f), TestContext.Current.CancellationToken);
        AssertAllPixelsInPalette(img, Palettes.Green4);
    }

    [Fact]
    public void FixedPalette_UseLab_SnapsToPaletteAndDiffersFromRgbOnHardCases()
    {
        var imgRgb = MakeGradient().Clone(ctx => ctx.Quantize(Palettes.Ansi16, DitherMethod.None, useLab: false), TestContext.Current.CancellationToken);
        var imgLab = MakeGradient().Clone(ctx => ctx.Quantize(Palettes.Ansi16, DitherMethod.None, useLab: true), TestContext.Current.CancellationToken);

        AssertAllPixelsInPalette(imgRgb, Palettes.Ansi16);
        AssertAllPixelsInPalette(imgLab, Palettes.Ansi16);
        Assert.True(ImageSimilarity.CountDifferingPixels(imgRgb, imgLab) > 0);
    }

    [Fact]
    public void ErrorDiffusion_Serpentine_IsDeterministicAndDiffersFromRaster()
    {
        var a = MakeGradient().Clone(ctx => ctx.Quantize(Palettes.Mono2, DitherMethod.Atkinson, serpentine: true), TestContext.Current.CancellationToken);
        var b = MakeGradient().Clone(ctx => ctx.Quantize(Palettes.Mono2, DitherMethod.Atkinson, serpentine: true), TestContext.Current.CancellationToken);
        var raster = MakeGradient().Clone(ctx => ctx.Quantize(Palettes.Mono2, DitherMethod.Atkinson, serpentine: false), TestContext.Current.CancellationToken);

        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(a, b));
        Assert.True(ImageSimilarity.CountDifferingPixels(a, raster) > 0);
    }

    [Fact]
    public void FixedPalette_EmptyThrows()
    {
        Assert.Throws<ArgumentException>(() => new Quantize(Array.Empty<Color>()));
    }

    [Fact]
    public void RetroPalettes_ExpectedCounts()
    {
        Assert.Equal(16, Palettes.Ansi16.Count);
        Assert.Equal(16, Palettes.Win16.Count);
        Assert.Equal(16, Palettes.Mac16.Count);
        Assert.Equal(16, Palettes.Cga16.Count);
        Assert.Equal(4, Palettes.Green4.Count);
        Assert.Equal(2, Palettes.Mono2.Count);
        Assert.Equal(216, Palettes.WebSafe216.Count);
    }

    [Theory]
    [InlineData(OrderedDitherMethod.Bayer2x2)]
    [InlineData(OrderedDitherMethod.BlueNoise)]
    public void RetroQuantizers_SupportNewOrderedDitherMethods(OrderedDitherMethod method)
    {
        var img = MakeGradient().Clone(ctx => ctx.Apply(new CgaQuantize(dither: method, strength: 0.5f)), TestContext.Current.CancellationToken);
        Assert.Equal(32, img.Width);
        Assert.Equal(32, img.Height);
    }
}
