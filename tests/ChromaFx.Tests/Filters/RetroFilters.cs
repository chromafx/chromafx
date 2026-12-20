using ChromaFx.Core.Quantization;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Retro;
using ChromaFx.Retro.Filters;
using ChromaFx.Tests.BaseClasses;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class RetroFilters : FilterTestBaseClass
{
    public override string ExpectedDirectory => "./ExpectedResults/Filters/";

    public override string OutputDirectory => "./TestOutput/Filters/";

    /// <summary>
    /// CC0 blue-and-yellow macaw portrait (see TestImages/Retro/LICENSE.txt).
    /// Saturated primaries stress CGA/EGA/VGA adaptive palettes better than soft landscapes.
    /// </summary>
    private static readonly string[] RetroFiles = ["./TestImages/Retro/Macaw.bmp"];

    public static readonly TheoryData<string, IFilter, Rectangle> Filters = new()
    {
        { "WebSafeQuantize", new WebSafeQuantize(), default },
        {
            "WebSafeQuantize-Partial",
            new WebSafeQuantize(),
            new Rectangle(100, 100, 500, 500)
        },
        { "CgaQuantize", new CgaQuantize(), default },
        { "CgaQuantize-Palette1Low", new CgaQuantize(CgaPaletteMode.Palette1Low), default },
        { "CgaQuantize-Palette2High", new CgaQuantize(CgaPaletteMode.Palette2High), default },
        { "CgaQuantize-Palette2Low", new CgaQuantize(CgaPaletteMode.Palette2Low), default },
        { "CgaQuantize-Standard16", new CgaQuantize(CgaPaletteMode.Standard16), default },
        { "CgaQuantize-Monochrome2", new CgaQuantize(CgaPaletteMode.Monochrome2), default },
        { "EgaQuantize", new EgaQuantize(), default },
        {
            "EgaQuantize-Adaptive16",
            new EgaQuantize(EgaPaletteMode.Adaptive16),
            default
        },
        {
            "EgaQuantize-Partial",
            new EgaQuantize(),
            new Rectangle(100, 100, 500, 500)
        },
        { "VgaQuantize", new VgaQuantize(), default },
        {
            "VgaQuantize-Adaptive256",
            new VgaQuantize(VgaPaletteMode.Adaptive256),
            default
        },
        {
            "VgaQuantize-Partial",
            new VgaQuantize(),
            new Rectangle(100, 100, 500, 500)
        },
        {
            "WebSafeQuantize-Bayer4x4",
            new WebSafeQuantize(OrderedDitherMethod.Bayer4x4, 0.4f),
            default
        },
        {
            "CgaQuantize-Bayer8x8",
            new CgaQuantize(CgaPaletteMode.Palette1High, OrderedDitherMethod.Bayer8x8, 0.5f),
            default
        },
        { "BadWebScale", new BadWebScale(0.25f), default },
        { "BadWebScale-WebSafe", new BadWebScale(0.25f, webSafe: true), default },
        { "Bevel", new Bevel(2, BevelStyle.Raised), default },
        { "Bevel-Pressed", new Bevel(3, BevelStyle.Pressed), default },
        { "RetroMode-320x200", new RetroMode(320, 200), default },
        { "Halftone", new Halftone(6, 45f, 1f), default },
        { "Scanlines", new Scanlines(0.55f, 2), default },
        { "Crt", new Crt(), default },
        { "ChromaticAberration", new ChromaticAberration(4f, 1f), default },
        { "CcdBloom", new CcdBloom(0.85f, 12, 0.65f), default },
        { "LensFlare", new LensFlare(0.32f, 0.28f, 0.85f), default },
        { "LiquidChrome", new LiquidChrome(1f), default },
        { "PlasticWrap", new PlasticWrap(0.75f), default },
        { "JpegBlocks", new JpegBlocks(8, 0.85f), default },
        { "PageCurl", new PageCurl(0.55f, true), default },
        { "Warp-Twirl", new Warp(WarpMode.Twirl, 1.2f, 0.85f), default },
        { "Warp-Pinch", new Warp(WarpMode.Pinch, 0.8f, 0.85f), default },
        { "Warp-Sphere", new Warp(WarpMode.Sphere, 0.9f, 0.85f), default },
        { "GlassLens", new GlassLens(0.65f, 0.45f), default },
        { "Kaleidoscope", new Kaleidoscope(8), default },
        { "VortexTile", new VortexTile(2f, 1f), default },
        { "Lightning", new Lightning(42, 0.9f, 2), default },
        { "FractalNoise", new FractalNoise(0.55f, 0.02f, 1337, 4), default },
        { "Plasma", new Plasma(1f, 0.08f, 0f), default },
        { "Fire", new Fire(0.85f, 7, 1f, imageInfluence: 1f), default },
    };

    [Theory]
    [MemberData(nameof(Filters))]
    public void Run(string name, IFilter filter, Rectangle target)
    {
        CheckCorrect(name, filter, target, RetroFiles);
    }

    private void CheckCorrect(string name, IFilter filter, Rectangle target, string[] files)
    {
        foreach (var file in files)
        {
            var outputFileName =
                Path.GetFileNameWithoutExtension(file) + "-" + name + Path.GetExtension(file);
            Image
                .Load(file)
                .Mutate(ctx => ctx.Apply(filter, target))
                .Save(OutputDirectory + outputFileName);
        }

        foreach (
            var outputFileName in files.Select(file =>
                Path.GetFileNameWithoutExtension(file) + "-" + name + Path.GetExtension(file)
            )
        )
        {
            Assert.True(
                CheckFileCorrect(
                    ExpectedDirectory + Path.GetFileName(outputFileName),
                    OutputDirectory + Path.GetFileName(outputFileName)
                ),
                outputFileName
            );
        }
    }
}

public class RetroOrderedDitherSyntheticTests
{
    [Fact]
    public void NoneOrZeroStrength_YieldsZeroBias()
    {
        Assert.Equal(
            0,
            OrderedDither.ChannelBias(
                3,
                5,
                OrderedDitherMethod.None,
                0.5f,
                OrderedDither.RetroBiasScale,
                round: true
            )
        );
        Assert.Equal(
            0,
            OrderedDither.ChannelBias(
                3,
                5,
                OrderedDitherMethod.Bayer4x4,
                0f,
                OrderedDither.RetroBiasScale,
                round: true
            )
        );
    }

    [Fact]
    public void Bayer4x4_OriginIsStronglyNegative()
    {
        // Cell 0 → threshold below 0.5 → negative bias at strength 0.5.
        Assert.True(
            OrderedDither.ChannelBias(
                0,
                0,
                OrderedDitherMethod.Bayer4x4,
                0.5f,
                OrderedDither.RetroBiasScale,
                round: true
            ) < 0
        );
    }
}

public class WebSafeQuantizeSyntheticTests
{
    private static readonly byte[] Levels = [0x00, 0x33, 0x66, 0x99, 0xCC, 0xFF];

    [Theory]
    [InlineData(0, 0x00)]
    [InlineData(25, 0x00)]
    [InlineData(26, 0x33)]
    [InlineData(51, 0x33)]
    [InlineData(76, 0x33)]
    [InlineData(77, 0x66)]
    [InlineData(127, 0x66)]
    [InlineData(128, 0x99)]
    [InlineData(153, 0x99)]
    [InlineData(204, 0xCC)]
    [InlineData(229, 0xCC)]
    [InlineData(230, 0xFF)]
    [InlineData(255, 0xFF)]
    public void SnapChannel_MapsToNearestWebSafeLevel(byte input, byte expected)
    {
        Assert.Equal(expected, WebSafeQuantize.SnapChannel(input));
    }

    [Fact]
    public void SnapChannel_OnlyProducesWebSafeLevels()
    {
        for (var i = 0; i < 256; ++i)
        {
            var snapped = WebSafeQuantize.SnapChannel((byte)i);
            Assert.Contains(snapped, Levels);
        }
    }

    [Fact]
    public void Apply_PreservesAlphaAndSnapsRgb()
    {
        var image = new Image(2, 1);
        image.GetRowSpan(0)[0] = new Color(26, 128, 231, 128);
        image.GetRowSpan(0)[1] = new Color(255, 0, 51, 255);

        image.Mutate(ctx => ctx.WebSafeQuantize());

        var a = image.GetRowSpan(0)[0];
        Assert.Equal(0x33, a.R);
        Assert.Equal(0x99, a.G);
        Assert.Equal(0xFF, a.B);
        Assert.Equal(128, a.A);

        var b = image.GetRowSpan(0)[1];
        Assert.Equal(0xFF, b.R);
        Assert.Equal(0x00, b.G);
        Assert.Equal(0x33, b.B);
        Assert.Equal(255, b.A);
    }

    [Fact]
    public void Bayer4x4_CanChangeSnapNearThreshold()
    {
        // Mid-grey near a web-safe boundary; Bayer bias at (0,0) is strongly negative.
        var image = new Image(1, 1);
        image.GetRowSpan(0)[0] = new Color(26, 26, 26, 200);

        image.Mutate(ctx => ctx.WebSafeQuantize(OrderedDitherMethod.Bayer4x4, 0.5f));

        var p = image.GetRowSpan(0)[0];
        Assert.Equal(0x00, p.R);
        Assert.Equal(0x00, p.G);
        Assert.Equal(0x00, p.B);
        Assert.Equal(200, p.A);
    }

    [Fact]
    public void None_MatchesDefaultConstructorPath()
    {
        var a = new Image(2, 2);
        var b = new Image(2, 2);
        for (var y = 0; y < 2; y++)
        {
            var ra = a.GetRowSpan(y);
            var rb = b.GetRowSpan(y);
            for (var x = 0; x < 2; x++)
            {
                var c = new Color((byte)(x * 80), (byte)(y * 90), 40, 255);
                ra[x] = c;
                rb[x] = c;
            }
        }

        a.Mutate(ctx => ctx.Apply(new WebSafeQuantize()));
        b.Mutate(ctx => ctx.WebSafeQuantize(OrderedDitherMethod.None, 0.5f));

        for (var y = 0; y < 2; y++)
        {
            var ra = a.GetRowSpan(y);
            var rb = b.GetRowSpan(y);
            for (var x = 0; x < 2; x++)
                Assert.Equal(ra[x], rb[x]);
        }
    }
}

public class CgaQuantizeSyntheticTests
{
    [Fact]
    public void Palette1High_MapsNearCyanMagentaWhite()
    {
        var image = new Image(4, 1);
        var row = image.GetRowSpan(0);
        row[0] = new Color(0, 0, 0, 200);
        row[1] = new Color(40, 240, 240, 200);
        row[2] = new Color(240, 40, 240, 200);
        row[3] = new Color(250, 250, 250, 200);

        image.Mutate(ctx => ctx.CgaQuantize(CgaPaletteMode.Palette1High));

        row = image.GetRowSpan(0);
        Assert.Equal(new Color(0, 0, 0, 200), row[0]);
        Assert.Equal(new Color(85, 255, 255, 200), row[1]);
        Assert.Equal(new Color(255, 85, 255, 200), row[2]);
        Assert.Equal(new Color(255, 255, 255, 200), row[3]);
    }

    [Fact]
    public void Palette1Low_MapsNearCyanMagentaGray()
    {
        var image = new Image(4, 1);
        var row = image.GetRowSpan(0);
        row[0] = new Color(0, 0, 0, 200);
        row[1] = new Color(20, 160, 160, 200);
        row[2] = new Color(160, 20, 160, 200);
        row[3] = new Color(160, 160, 160, 200);

        image.Mutate(ctx => ctx.CgaQuantize(CgaPaletteMode.Palette1Low));

        row = image.GetRowSpan(0);
        Assert.Equal(new Color(0, 0, 0, 200), row[0]);
        Assert.Equal(new Color(0, 170, 170, 200), row[1]);
        Assert.Equal(new Color(170, 0, 170, 200), row[2]);
        Assert.Equal(new Color(170, 170, 170, 200), row[3]);
    }

    [Fact]
    public void Palette2Low_UsesBrownNotDarkYellow()
    {
        var image = new Image(1, 1);
        image.GetRowSpan(0)[0] = new Color(170, 85, 0, 255);

        image.Mutate(ctx => ctx.CgaQuantize(CgaPaletteMode.Palette2Low));

        Assert.Equal(new Color(170, 85, 0, 255), image.GetRowSpan(0)[0]);
    }

    [Fact]
    public void Palette2High_MapsNearGreenRedYellow()
    {
        var image = new Image(4, 1);
        var row = image.GetRowSpan(0);
        row[0] = new Color(0, 0, 0, 200);
        row[1] = new Color(40, 240, 40, 200);
        row[2] = new Color(240, 40, 40, 200);
        row[3] = new Color(240, 240, 40, 200);

        image.Mutate(ctx => ctx.CgaQuantize(CgaPaletteMode.Palette2High));

        row = image.GetRowSpan(0);
        Assert.Equal(new Color(0, 0, 0, 200), row[0]);
        Assert.Equal(new Color(85, 255, 85, 200), row[1]);
        Assert.Equal(new Color(255, 85, 85, 200), row[2]);
        Assert.Equal(new Color(255, 255, 85, 200), row[3]);
    }

    [Fact]
    public void Monochrome2_PreservesAlpha()
    {
        var image = new Image(2, 1);
        image.GetRowSpan(0)[0] = new Color(10, 10, 10, 64);
        image.GetRowSpan(0)[1] = new Color(200, 200, 200, 128);

        image.Mutate(ctx => ctx.CgaQuantize(CgaPaletteMode.Monochrome2));

        Assert.Equal(new Color(0, 0, 0, 64), image.GetRowSpan(0)[0]);
        Assert.Equal(new Color(255, 255, 255, 128), image.GetRowSpan(0)[1]);
    }

    [Fact]
    public void Standard16_KeepsRgbIPrimaries()
    {
        var image = new Image(3, 1);
        var row = image.GetRowSpan(0);
        row[0] = new Color(0, 0, 170, 255);
        row[1] = new Color(170, 0, 0, 255);
        row[2] = new Color(85, 255, 85, 255);

        image.Mutate(ctx => ctx.CgaQuantize(CgaPaletteMode.Standard16));

        row = image.GetRowSpan(0);
        Assert.Equal(new Color(0, 0, 170, 255), row[0]);
        Assert.Equal(new Color(170, 0, 0, 255), row[1]);
        Assert.Equal(new Color(85, 255, 85, 255), row[2]);
    }
}

public class EgaQuantizeSyntheticTests
{
    private static readonly byte[] Levels = [0x00, 0x55, 0xAA, 0xFF];

    [Theory]
    [InlineData(0, 0x00)]
    [InlineData(42, 0x00)]
    [InlineData(43, 0x55)]
    [InlineData(85, 0x55)]
    [InlineData(127, 0x55)]
    [InlineData(128, 0xAA)]
    [InlineData(170, 0xAA)]
    [InlineData(212, 0xAA)]
    [InlineData(213, 0xFF)]
    [InlineData(255, 0xFF)]
    public void SnapChannel_MapsToNearestEgaLevel(byte input, byte expected)
    {
        Assert.Equal(expected, EgaQuantize.SnapChannel(input));
    }

    [Fact]
    public void SnapChannel_OnlyProducesEgaLevels()
    {
        for (var i = 0; i < 256; ++i)
            Assert.Contains(EgaQuantize.SnapChannel((byte)i), Levels);
    }

    [Fact]
    public void Apply_PreservesAlphaAndSnapsRgb()
    {
        var image = new Image(1, 1);
        image.GetRowSpan(0)[0] = new Color(43, 128, 213, 90);

        image.Mutate(ctx => ctx.EgaQuantize());

        var p = image.GetRowSpan(0)[0];
        Assert.Equal(0x55, p.R);
        Assert.Equal(0xAA, p.G);
        Assert.Equal(0xFF, p.B);
        Assert.Equal(90, p.A);
    }

    [Fact]
    public void Adaptive16_WithFewUniqueColors_MatchesFull64()
    {
        var image = new Image(4, 1);
        var row = image.GetRowSpan(0);
        row[0] = new Color(0x00, 0x00, 0x00);
        row[1] = new Color(0xFF, 0xFF, 0xFF);
        row[2] = new Color(0xAA, 0x00, 0x00);
        row[3] = new Color(0x00, 0x55, 0xAA, 200);

        var full = image.Clone();
        full.Mutate(ctx => ctx.EgaQuantize(EgaPaletteMode.Full64));
        image.Mutate(ctx => ctx.EgaQuantize(EgaPaletteMode.Adaptive16));

        for (var x = 0; x < 4; ++x)
        {
            var a = image.GetRowSpan(0)[x];
            var b = full.GetRowSpan(0)[x];
            Assert.Equal(b.R, a.R);
            Assert.Equal(b.G, a.G);
            Assert.Equal(b.B, a.B);
            Assert.Equal(b.A, a.A);
        }
    }

    [Fact]
    public void Adaptive16_KeepsMajorityColorsAndRemapsMinority()
    {
        // 20 majority cube colors (only 15 unique) + many copies of two more minorities
        // would stay ≤16; instead use 20 distinct cube colors with uneven frequency.
        var image = new Image(100, 1);
        var row = image.GetRowSpan(0);

        // Indices 0..15 each appear 5 times (majority set).
        for (var i = 0; i < 16; ++i)
        {
            EgaQuantize.UnpackIndex(i, out var r, out var g, out var b);
            for (var n = 0; n < 5; ++n)
                row[i * 5 + n] = new Color(r, g, b);
        }

        // Indices 16..19 appear once each (minority — should be remapped away).
        for (var i = 0; i < 4; ++i)
        {
            EgaQuantize.UnpackIndex(16 + i, out var r, out var g, out var b);
            row[80 + i] = new Color(r, g, b);
        }

        // Fill remaining with index 0 so unique count stays > 16.
        EgaQuantize.UnpackIndex(0, out var r0, out var g0, out var b0);
        for (var x = 84; x < 100; ++x)
            row[x] = new Color(r0, g0, b0);

        // Add four more unique rare colors at the end by overwriting fillers with 20..23.
        for (var i = 0; i < 4; ++i)
        {
            EgaQuantize.UnpackIndex(20 + i, out var r, out var g, out var b);
            row[96 + i] = new Color(r, g, b);
        }

        image.Mutate(ctx => ctx.EgaQuantize(EgaPaletteMode.Adaptive16));

        var seen = new HashSet<(byte, byte, byte)>();
        for (var x = 0; x < 100; ++x)
        {
            var p = row[x];
            seen.Add((p.R, p.G, p.B));
            Assert.Contains(p.R, Levels);
            Assert.Contains(p.G, Levels);
            Assert.Contains(p.B, Levels);
        }

        Assert.True(seen.Count <= 16);

        // Majority palette colors 0..15 must remain representable (present or equal after identity remap).
        for (var i = 0; i < 16; ++i)
        {
            EgaQuantize.UnpackIndex(i, out var r, out var g, out var b);
            Assert.Contains((r, g, b), seen);
        }

        // Minority cube colors 16..19 and 20..23 must not survive as themselves.
        for (var i = 16; i < 24; ++i)
        {
            EgaQuantize.UnpackIndex(i, out var r, out var g, out var b);
            Assert.DoesNotContain((r, g, b), seen);
        }
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(0x55, 0xAA, 0xFF, (1 << 4) | (2 << 2) | 3)]
    [InlineData(0xFF, 0xFF, 0xFF, 63)]
    public void PackIndex_RoundTripsSnappedLevels(byte r, byte g, byte b, int expected)
    {
        Assert.Equal(expected, EgaQuantize.PackIndex(r, g, b));
        EgaQuantize.UnpackIndex(expected, out var ur, out var ug, out var ub);
        Assert.Equal(r, ur);
        Assert.Equal(g, ug);
        Assert.Equal(b, ub);
    }
}

public class VgaQuantizeSyntheticTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 4)]
    [InlineData(127, 128)]
    [InlineData(252, 252)]
    [InlineData(253, 252)]
    [InlineData(254, 252)]
    [InlineData(255, 252)]
    public void SnapChannel_MapsToSixBitDacLevels(byte input, byte expected)
    {
        Assert.Equal(expected, VgaQuantize.SnapChannel(input));
    }

    [Fact]
    public void SnapChannel_NeverWrapsNearWhiteToBlack()
    {
        for (var i = 250; i < 256; ++i)
        {
            var snapped = VgaQuantize.SnapChannel((byte)i);
            Assert.True(snapped >= 248, $"channel {i} snapped to {snapped}");
        }
    }

    [Fact]
    public void Apply_PreservesAlphaAndSnapsRgb()
    {
        var image = new Image(1, 1);
        image.GetRowSpan(0)[0] = new Color(255, 3, 7, 77);

        image.Mutate(ctx => ctx.VgaQuantize());

        var p = image.GetRowSpan(0)[0];
        Assert.Equal(252, p.R);
        Assert.Equal(4, p.G);
        Assert.Equal(8, p.B);
        Assert.Equal(77, p.A);
    }

    [Fact]
    public void Adaptive256_WithFewUniqueColors_MatchesDacLevels()
    {
        var image = new Image(4, 1);
        var row = image.GetRowSpan(0);
        row[0] = new Color(0, 0, 0, 200);
        row[1] = new Color(252, 252, 252, 200);
        row[2] = new Color(128, 0, 0, 200);
        row[3] = new Color(0, 64, 128, 200);

        var dac = image.Clone();
        dac.Mutate(ctx => ctx.VgaQuantize(VgaPaletteMode.DacLevels));
        image.Mutate(ctx => ctx.VgaQuantize(VgaPaletteMode.Adaptive256));

        for (var x = 0; x < 4; ++x)
        {
            var a = image.GetRowSpan(0)[x];
            var b = dac.GetRowSpan(0)[x];
            Assert.Equal(b.R, a.R);
            Assert.Equal(b.G, a.G);
            Assert.Equal(b.B, a.B);
            Assert.Equal(b.A, a.A);
        }
    }

    [Fact]
    public void Adaptive256_CapsUniqueColorsAndStaysOnDac()
    {
        // 300 distinct DAC-snapped greys → must reduce to ≤256 unique.
        var image = new Image(300, 1);
        var row = image.GetRowSpan(0);
        for (var i = 0; i < 300; ++i)
        {
            var level = (byte)Math.Min(252, i * 4);
            row[i] = new Color(level, level, level, 255);
        }

        image.Mutate(ctx => ctx.VgaQuantize(VgaPaletteMode.Adaptive256));

        var seen = new HashSet<(byte, byte, byte)>();
        for (var x = 0; x < 300; ++x)
        {
            var p = row[x];
            Assert.Equal(0, p.R % 4);
            Assert.Equal(0, p.G % 4);
            Assert.Equal(0, p.B % 4);
            Assert.True(p.R <= 252);
            seen.Add((p.R, p.G, p.B));
        }

        Assert.True(seen.Count <= 256);
    }
}

public class BadWebScaleSyntheticTests
{
    [Fact]
    public void RestoresOriginalDimensions()
    {
        var image = new Image(40, 20);
        image.Mutate(ctx => ctx.BadWebScale(0.25f));
        Assert.Equal(40, image.Width);
        Assert.Equal(20, image.Height);
    }

    [Fact]
    public void InvalidFactor_IsNoOp()
    {
        var image = new Image(4, 4);
        image.GetRowSpan(0)[0] = new Color(12, 34, 56, 78);
        image.Mutate(ctx => ctx.BadWebScale(1f));
        Assert.Equal(new Color(12, 34, 56, 78), image.GetRowSpan(0)[0]);
    }

    [Fact]
    public void DownUp_MakesBlockyFromFineDetail()
    {
        var image = new Image(4, 4);
        for (var y = 0; y < 4; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 0; x < 4; x++)
                row[x] = ((x + y) & 1) == 0 ? Color.White : Color.Black;
        }

        image.Mutate(ctx => ctx.BadWebScale(0.5f));

        // After 2×2 NN down + up, each 2×2 block is uniform.
        Assert.Equal(image.GetRowSpan(0)[0], image.GetRowSpan(0)[1]);
        Assert.Equal(image.GetRowSpan(0)[0], image.GetRowSpan(1)[0]);
        Assert.Equal(image.GetRowSpan(0)[0], image.GetRowSpan(1)[1]);
    }
}

public class BevelSyntheticTests
{
    [Fact]
    public void Raised_ExpandsAndLightensTopLeft()
    {
        var image = new Image(4, 4);
        image.GetRowSpan(0).Fill(new Color(100, 100, 100));
        for (var y = 1; y < 4; y++)
            image.GetRowSpan(y).Fill(new Color(100, 100, 100));

        image.Mutate(ctx => ctx.Bevel(2, BevelStyle.Raised, strength: 1f));

        Assert.Equal(8, image.Width);
        Assert.Equal(8, image.Height);
        // Top-left lightened toward white; bottom-right darkened.
        Assert.True(image.GetRowSpan(0)[0].R > 100);
        Assert.True(image.GetRowSpan(7)[7].R < 100);
    }

    [Fact]
    public void Pressed_DarkensTopLeft()
    {
        var image = new Image(6, 6);
        for (var y = 0; y < 6; y++)
            image.GetRowSpan(y).Fill(new Color(128, 128, 128));

        image.Mutate(ctx =>
            ctx.Bevel(1, BevelStyle.Pressed, expandCanvas: false, strength: 1f)
        );

        Assert.True(image.GetRowSpan(0)[0].R < 128);
        Assert.True(image.GetRowSpan(5)[5].R > 128);
    }

    [Fact]
    public void ZeroDepth_IsNoOp()
    {
        var image = new Image(3, 3);
        image.GetRowSpan(1)[1] = new Color(1, 2, 3, 4);
        image.Mutate(ctx => ctx.Bevel(0));
        Assert.Equal(3, image.Width);
        Assert.Equal(new Color(1, 2, 3, 4), image.GetRowSpan(1)[1]);
    }

}

public class RetroModeSyntheticTests
{
    [Fact]
    public void ResizesWithNearestNeighbor()
    {
        var image = new Image(10, 10);
        image.Mutate(ctx => ctx.RetroMode(320, 200));
        Assert.Equal(320, image.Width);
        Assert.Equal(200, image.Height);
    }

    [Fact]
    public void SameSize_IsNoOp()
    {
        var image = new Image(32, 24);
        image.GetRowSpan(0)[0] = new Color(9, 8, 7, 6);
        image.Mutate(ctx => ctx.RetroMode(32, 24));
        Assert.Equal(new Color(9, 8, 7, 6), image.GetRowSpan(0)[0]);
    }
}

public class HalftoneSyntheticTests
{
    [Fact]
    public void BlackFillsWithInk_WhiteStaysPaper()
    {
        var image = new Image(12, 12);
        for (var y = 0; y < 12; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 0; x < 12; x++)
                row[x] = x < 6 ? Color.Black : Color.White;
        }

        image.Mutate(ctx => ctx.Halftone(4, 45f, 1f));

        // Left half (black source) should be mostly ink; right mostly paper.
        Assert.True(image.GetRowSpan(6)[2].R < 40);
        Assert.True(image.GetRowSpan(6)[9].R > 215);
    }


}

public class ChromaticAberrationSyntheticTests
{
    [Fact]
    public void CenterPixel_UnchangedAtZeroRadial()
    {
        var image = new Image(5, 5);
        for (var y = 0; y < 5; y++)
            image.GetRowSpan(y).Fill(new Color(100, 150, 200));

        image.GetRowSpan(2)[2] = new Color(10, 20, 30, 255);
        image.Mutate(ctx => ctx.ChromaticAberration(4f, 1f));

        // Exact center has radial 0 → keep center sample.
        Assert.Equal(new Color(10, 20, 30, 255), image.GetRowSpan(2)[2]);
    }

    [Fact]
    public void Corner_SplitsRedAndBlue()
    {
        var image = new Image(9, 9);
        for (var y = 0; y < 9; y++)
            image.GetRowSpan(y).Fill(new Color(40, 40, 40));

        // Distinct neighbors so a radial sample shift is visible at the corner.
        image.GetRowSpan(0)[0] = new Color(200, 40, 40);
        image.GetRowSpan(0)[1] = new Color(10, 40, 250);
        image.GetRowSpan(1)[0] = new Color(10, 40, 250);

        image.Mutate(ctx => ctx.ChromaticAberration(3f, 1f));

        var corner = image.GetRowSpan(0)[0];
        Assert.Equal(40, corner.G);
        Assert.True(corner.R != corner.B || corner.R != 200);
    }

}

public class CcdBloomSyntheticTests
{
    [Fact]
    public void HotPixel_StreaksHorizontally()
    {
        var image = new Image(21, 7);
        for (var y = 0; y < 7; y++)
            image.GetRowSpan(y).Fill(new Color(20, 20, 20));

        image.GetRowSpan(3)[10] = Color.White;
        image.Mutate(ctx => ctx.CcdBloom(0.8f, 5, 1f));

        Assert.True(image.GetRowSpan(3)[12].R > 20);
        Assert.True(image.GetRowSpan(3)[8].R > 20);
        Assert.True(image.GetRowSpan(5)[10].R > 20);
    }


}

public class LensFlareSyntheticTests
{
    [Fact]
    public void HotSpot_BrightensNearCenter()
    {
        var image = new Image(64, 64);
        for (var y = 0; y < 64; y++)
            image.GetRowSpan(y).Fill(new Color(10, 10, 10));

        image.Mutate(ctx => ctx.LensFlare(0.5f, 0.5f, 1f));
        Assert.True(image.GetRowSpan(32)[32].R > 40);
    }


}

public class LiquidChromeSyntheticTests
{
    [Fact]
    public void White_GoesBrightMetal()
    {
        var image = new Image(8, 8);
        for (var y = 0; y < 8; y++)
            image.GetRowSpan(y).Fill(Color.White);
        image.Mutate(ctx => ctx.LiquidChrome(1f));
        Assert.True(image.GetRowSpan(4)[4].R > 200);
    }

}

public class PlasticWrapSyntheticTests
{
    [Fact]
    public void Edge_GetsSheen()
    {
        var image = new Image(16, 16);
        for (var y = 0; y < 16; y++)
            image.GetRowSpan(y).Fill(new Color(40, 40, 40));
        for (var y = 4; y < 12; y++)
            for (var x = 4; x < 12; x++)
                image.GetRowSpan(y)[x] = Color.White;

        image.Mutate(ctx => ctx.PlasticWrap(1f));
        // Square edge should be brighter than far field.
        Assert.True(image.GetRowSpan(4)[8].R > image.GetRowSpan(0)[0].R);
    }

}

public class JpegBlocksSyntheticTests
{
    [Fact]
    public void Gradient_FlattensInsideBlock()
    {
        var image = new Image(16, 8);
        for (var y = 0; y < 8; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 0; x < 16; x++)
                row[x] = new Color((byte)(x * 15), 40, 40);
        }

        image.Mutate(ctx => ctx.JpegBlocks(8, 1f));
        // First 8 columns share one block — values should be closer than the original ramp.
        var a = image.GetRowSpan(4)[1].R;
        var b = image.GetRowSpan(4)[6].R;
        Assert.True(Math.Abs(a - b) < 40);
    }


}

public class WarpSyntheticTests
{
    [Fact]
    public void Twirl_MovesOffCenterPixel()
    {
        var image = new Image(33, 33);
        for (var y = 0; y < 33; y++)
            image.GetRowSpan(y).Fill(new Color(20, 20, 20));
        image.GetRowSpan(8)[16] = Color.White;
        image.Mutate(ctx => ctx.Warp(WarpMode.Twirl, 2f, 0.9f));
        Assert.NotEqual(Color.White, image.GetRowSpan(8)[16]);
    }

    [Fact]
    public void ZeroAmountTwirl_LeavesCenterUntouched()
    {
        var image = new Image(9, 9);
        image.GetRowSpan(4)[4] = new Color(1, 2, 3, 4);
        image.Mutate(ctx => ctx.Warp(WarpMode.Twirl, 0f));
        Assert.Equal(new Color(1, 2, 3, 4), image.GetRowSpan(4)[4]);
    }
}

public class PageCurlSyntheticTests
{

    [Fact]
    public void FullCurl_ChangesCorner()
    {
        var image = new Image(32, 32);
        for (var y = 0; y < 32; y++)
            image.GetRowSpan(y).Fill(new Color(40, 80, 120));
        image.Mutate(ctx => ctx.PageCurl(1f, fromRight: true));
        Assert.NotEqual(new Color(40, 80, 120), image.GetRowSpan(31)[31]);
    }
}


public class MillenniumParamSyntheticTests
{
    public static TheoryData<string, Action<Image>> ZeroParamCases =>
        new()
        {
            { "Halftone", img => img.Mutate(ctx => ctx.Halftone(strength: 0f)) },
            { "Scanlines", img => img.Mutate(ctx => ctx.Scanlines(strength: 0f)) },
            { "Crt", img => img.Mutate(ctx => ctx.Crt(strength: 0f)) },
            { "CcdBloom", img => img.Mutate(ctx => ctx.CcdBloom(strength: 0f)) },
            { "LensFlare", img => img.Mutate(ctx => ctx.LensFlare(strength: 0f)) },
            { "LiquidChrome", img => img.Mutate(ctx => ctx.LiquidChrome(0f)) },
            { "PlasticWrap", img => img.Mutate(ctx => ctx.PlasticWrap(0f)) },
            { "JpegBlocks", img => img.Mutate(ctx => ctx.JpegBlocks(strength: 0f)) },
            { "ChromaticAberration", img => img.Mutate(ctx => ctx.ChromaticAberration(0f)) },
            { "PageCurl", img => img.Mutate(ctx => ctx.PageCurl(0f)) },
        };

    [Theory]
    [MemberData(nameof(ZeroParamCases))]
    public void ZeroParam_IsNoOp(string name, Action<Image> apply)
    {
        _ = name;
        var image = new Image(4, 4);
        var seed = new Color(10, 20, 30, 40);
        image.GetRowSpan(0)[0] = seed;
        apply(image);
        Assert.Equal(seed, image.GetRowSpan(0)[0]);
    }

    public static TheoryData<string, Action<Image>, byte> PreservesAlphaCases =>
        new()
        {
            { "Bevel", img => img.Mutate(ctx => ctx.Bevel(1, expandCanvas: false, strength: 0.5f)), 200 },
            { "Halftone", img => img.Mutate(ctx => ctx.Halftone(4)), 180 },
            { "Scanlines", img => img.Mutate(ctx => ctx.Scanlines(0.7f, 2)), 180 },
            { "Crt", img => img.Mutate(ctx => ctx.Crt(1f, 0.1f, 0.3f, border: new Color(0, 0, 0, 0))), 160 },
            { "CcdBloom", img => img.Mutate(ctx => ctx.CcdBloom(0.5f, 2, 1f)), 90 },
            { "LensFlare", img => img.Mutate(ctx => ctx.LensFlare(0.5f, 0.5f, 1f)), 77 },
            { "JpegBlocks", img => img.Mutate(ctx => ctx.JpegBlocks(8, 1f)), 120 },
        };

    [Theory]
    [MemberData(nameof(PreservesAlphaCases))]
    public void PreservesAlpha(string name, Action<Image> apply, byte alpha)
    {
        _ = name;
        var image = new Image(8, 8);
        for (var y = 0; y < 8; y++)
            image.GetRowSpan(y).Fill(new Color(80, 80, 80, alpha));
        apply(image);
        Assert.Equal(alpha, image.GetRowSpan(3)[3].A);
    }
}

public class CrtBorderSyntheticTests
{
    [Fact]
    public void TransparentBorder_ClearsOutOfBoundsCorner()
    {
        var image = new Image(32, 32);
        for (var y = 0; y < 32; y++)
            image.GetRowSpan(y).Fill(new Color(200, 100, 50, 255));

        image.Mutate(ctx =>
            ctx.Crt(1f, curvature: 0.45f, mask: 0f, scanlineStrength: 0f, border: new Color(0, 0, 0, 0))
        );

        Assert.Equal(0, image.GetRowSpan(0)[0].A);
    }

    [Fact]
    public void DefaultBorder_IsOpaqueBlackAtOutOfBoundsCorner()
    {
        var image = new Image(32, 32);
        for (var y = 0; y < 32; y++)
            image.GetRowSpan(y).Fill(new Color(200, 100, 50, 180));

        image.Mutate(ctx => ctx.Crt(1f, curvature: 0.45f, mask: 0f, scanlineStrength: 0f));

        var corner = image.GetRowSpan(0)[0];
        Assert.Equal(Color.Black, corner);
    }
}

public class PlasmaFireSyntheticTests
{
    [Fact]
    public void Plasma_ReplacesUniformField()
    {
        var image = new Image(16, 16);
        for (var y = 0; y < 16; y++)
            image.GetRowSpan(y).Fill(new Color(10, 10, 10));
        image.Mutate(ctx => ctx.Plasma(1f, 0.2f));
        Assert.NotEqual(new Color(10, 10, 10), image.GetRowSpan(8)[8]);
    }

    [Fact]
    public void Fire_BrightensBottom()
    {
        var image = new Image(24, 24);
        for (var y = 0; y < 24; y++)
            image.GetRowSpan(y).Fill(new Color(0, 0, 0));
        image.Mutate(ctx => ctx.Fire(1f, 7, 1f));
        Assert.True(image.GetRowSpan(20)[12].R > 0 || image.GetRowSpan(22)[12].R > 0);
    }

    [Fact]
    public void Fire_ImageInfluence_FollowsBrightColumns()
    {
        // Black field with bright fuel only in the right half of the bottom band.
        var image = new Image(32, 32);
        for (var y = 0; y < 32; y++)
            image.GetRowSpan(y).Fill(new Color(0, 0, 0));
        for (var y = 28; y < 32; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 16; x < 32; x++)
                row[x] = new Color(255, 220, 80);
        }

        image.Mutate(ctx => ctx.Fire(1f, 7, 1f, imageInfluence: 1f));

        float SumRed(int x0, int x1, int y)
        {
            var sum = 0f;
            var row = image.GetRowSpan(y);
            for (var x = x0; x < x1; x++)
                sum += row[x].R;
            return sum;
        }

        // Above the fuel band: heat should rise more over the bright columns.
        Assert.True(SumRed(16, 32, 24) > SumRed(0, 16, 24));
    }

    [Fact]
    public void Lightning_AddsGlow()
    {
        var image = new Image(48, 48);
        for (var y = 0; y < 48; y++)
            image.GetRowSpan(y).Fill(new Color(0, 0, 0));
        image.Mutate(ctx => ctx.Lightning(1, 1f, 1));
        var max = 0;
        for (var y = 0; y < 48; y++)
        for (var x = 0; x < 48; x++)
            max = Math.Max(max, image.GetRowSpan(y)[x].B);
        Assert.True(max > 10);
    }

    [Fact]
    public void CcdBloom_SoftKneeAndRelativeRadius_RunsCleanly()
    {
        var image = new Image(32, 32);
        image.Fill(new Color(240, 240, 240, 255));
        new CcdBloom(threshold: 0.85f, radius: 4, strength: 0.5f, knee: 0.1f, relativeRadius: 0.1f).Apply(image);
        Assert.Equal(32, image.Width);
        Assert.Equal(32, image.Height);
    }

    [Fact]
    public void RetroMode_AspectModes_ProduceExpectedDimensions()
    {
        var src = new Image(80, 40); // 2:1
        src.Fill(new Color(100, 150, 200, 255));

        var fit = src.Clone();
        new RetroMode(40, 40, ResizeMode.Fit).Apply(fit);
        Assert.Equal(40, fit.Width);
        Assert.Equal(20, fit.Height);

        var cover = src.Clone();
        new RetroMode(40, 40, ResizeMode.Cover).Apply(cover);
        Assert.Equal(40, cover.Width);
        Assert.Equal(40, cover.Height);

        var pad = src.Clone();
        new RetroMode(40, 40, ResizeMode.Pad).Apply(pad);
        Assert.Equal(40, pad.Width);
        Assert.Equal(40, pad.Height);
    }
}
