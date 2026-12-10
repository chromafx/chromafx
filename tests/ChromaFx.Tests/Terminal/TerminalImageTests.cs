using System.Collections;
using Xunit;

namespace ChromaFx.Tests.Terminal;

public class TerminalImageTests
{
    [Fact]
    public void Kitty_FromPng_SingleChunk()
    {
        var png = EncodeTinyPng();
        var sequence = KittyGraphics.FromPng(png);
        Assert.StartsWith("\u001b_Ga=T,f=100,m=0;", sequence);
        Assert.EndsWith("\u001b\\", sequence);
        Assert.Equal(1, CountOccurrences(sequence, "\u001b_G"));
    }

    [Fact]
    public void Kitty_FromPng_ChunksLargePayload()
    {
        // Payload sized so base64 exceeds one 4096-byte APC chunk (need not be valid PNG).
        var raw = new byte[4000];
        raw.AsSpan().Fill(0x5A);
        var sequence = KittyGraphics.FromPng(raw);
        Assert.True(CountOccurrences(sequence, "\u001b_G") > 1);
        Assert.Contains("a=T,f=100", sequence);
        Assert.Contains("m=1;", sequence);
        Assert.Contains("m=0;", sequence);
        Assert.EndsWith("\u001b\\", sequence);
        Assert.True(
            sequence.LastIndexOf("m=1;", StringComparison.Ordinal)
                < sequence.LastIndexOf("m=0;", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void Kitty_IncludesCellSize()
    {
        var sequence = KittyGraphics.FromPng(EncodeTinyPng(), columns: 24, rows: 12);
        Assert.Contains(",c=24,r=12,", sequence);
    }

    [Fact]
    public void ITerm2_FromPng_Osc1337()
    {
        var png = EncodeTinyPng();
        var sequence = ITerm2InlineImage.FromPng(png, columns: 20, rows: 10);
        Assert.StartsWith("\u001b]1337;File=inline=1;size=", sequence);
        Assert.Contains(";width=20;height=10:", sequence);
        Assert.EndsWith("\u0007", sequence);
    }

    [Fact]
    public void Sixel_FromImage_DcsShape()
    {
        var image = new Image(2, 2, [new Color(255, 0, 0), new Color(0, 255, 0), new Color(0, 0, 255), new Color(255, 255, 0)]);
        var sequence = SixelGraphics.FromImage(image);
        Assert.StartsWith("\u001bP4;1;0q\"1;1;2;2", sequence);
        Assert.Contains("#0;2;", sequence);
        Assert.EndsWith("\u001b\\", sequence);
        Assert.Contains('-', sequence);
    }

    [Fact]
    public void Sixel_SolidImage_UsesRle()
    {
        var pixels = new Color[12 * 6];
        pixels.AsSpan().Fill(new Color(10, 20, 30));
        var sequence = SixelGraphics.FromImage(new Image(12, 6, pixels));
        Assert.Contains('!', sequence);
        Assert.Contains("#0;2;", sequence);
    }

    [Fact]
    public void Sixel_DirtyPooledBuffer_EmitsOnlyValidSixelChars()
    {
        // 2 colors × 64 px = 128-byte sixel buffer; plant a dirty one in the shared pool first.
        var dirty = System.Buffers.ArrayPool<byte>.Shared.Rent(128);
        dirty.AsSpan().Fill(0xFF);
        System.Buffers.ArrayPool<byte>.Shared.Return(dirty);

        var striped = new Color[64 * 64];
        for (var i = 0; i < striped.Length; i++)
            striped[i] = (i / 64) % 2 == 0 ? new Color(0, 0, 0) : new Color(255, 255, 255);
        var sequence = SixelGraphics.FromImage(new Image(64, 64, striped));

        Assert.DoesNotContain(sequence, c => c > '~');
    }

    [Fact]
    public void Sixel_RejectsInvalidMaxColors()
    {
        var image = new Image(1, 1, [new Color(1, 2, 3)]);
        Assert.Throws<ArgumentOutOfRangeException>(() => SixelGraphics.FromImage(image, maxColors: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SixelGraphics.FromImage(image, maxColors: 257));
    }

    [Fact]
    public void Sixel_DownsamplesToMaxWidth()
    {
        var pixels = new Color[40 * 10];
        pixels.AsSpan().Fill(new Color(200, 100, 50));
        var sequence = SixelGraphics.FromImage(new Image(40, 10, pixels), maxWidth: 10);
        Assert.Contains("\"1;1;10;2", sequence);
    }

    [Fact]
    public void Detect_KittyFromEnvironment()
    {
        var caps = TerminalImageCapabilities.Detect(
            new Hashtable
            {
                ["KITTY_WINDOW_ID"] = "1",
                ["TERM"] = "xterm-kitty",
            }
        );
        Assert.True(caps.SupportsKitty);
        Assert.Equal(TerminalImageProtocol.Kitty, caps.Preferred);
    }

    [Fact]
    public void Detect_ITerm2FromEnvironment()
    {
        var caps = TerminalImageCapabilities.Detect(
            new Hashtable { ["TERM_PROGRAM"] = "iTerm.app" }
        );
        Assert.True(caps.SupportsITerm2);
        Assert.Equal(TerminalImageProtocol.ITerm2, caps.Preferred);
    }

    [Fact]
    public void Detect_TabbyPrefersSixel()
    {
        var caps = TerminalImageCapabilities.Detect(
            new Hashtable
            {
                ["TERM_PROGRAM"] = "Tabby",
                ["COLORTERM"] = "truecolor",
                ["TERM"] = "xterm-256color",
            }
        );
        Assert.True(caps.SupportsSixel);
        Assert.False(caps.SupportsKitty);
        Assert.False(caps.SupportsITerm2);
        Assert.Equal(TerminalImageProtocol.Sixel, caps.Preferred);
    }

    [Fact]
    public void Detect_WindowsTerminalSupportsSixel()
    {
        var caps = TerminalImageCapabilities.Detect(
            new Hashtable { ["WT_SESSION"] = "guid", ["TERM"] = "xterm-256color" }
        );
        Assert.True(caps.SupportsSixel);
        Assert.Equal(TerminalImageProtocol.Sixel, caps.Preferred);
    }

    [Fact]
    public void Detect_KittyBeatsSixelWhenBothPresent()
    {
        var caps = TerminalImageCapabilities.Detect(
            new Hashtable
            {
                ["TERM_PROGRAM"] = "WezTerm",
                ["WT_SESSION"] = "guid",
            }
        );
        Assert.True(caps.SupportsKitty);
        Assert.True(caps.SupportsSixel);
        Assert.Equal(TerminalImageProtocol.Kitty, caps.Preferred);
    }

    [Fact]
    public void Detect_TrueColorFallsBackToAnsi()
    {
        var caps = TerminalImageCapabilities.Detect(
            new Hashtable { ["COLORTERM"] = "truecolor", ["TERM"] = "xterm-256color" }
        );
        Assert.False(caps.SupportsKitty);
        Assert.False(caps.SupportsITerm2);
        Assert.False(caps.SupportsSixel);
        Assert.True(caps.SupportsTrueColor);
        Assert.Equal(TerminalImageProtocol.AnsiArt, caps.Preferred);
    }

    [Fact]
    public void EncodePng_ThenKitty_RoundTripPattern()
    {
        var image = new Image(1, 1, [new Color(10, 20, 30)]);
        var sequence = KittyGraphics.FromPng(image.ToByteArray(ManagedFormats.Png), columns: 4, rows: 2);
        Assert.Contains(",c=4,r=2,", sequence);
        Assert.StartsWith("\u001b_Ga=T,f=100,", sequence);
    }

    [Fact]
    public void Detect_WezTermPrefersKitty()
    {
        var caps = TerminalImageCapabilities.Detect(
            new Hashtable { ["TERM_PROGRAM"] = "WezTerm" }
        );
        Assert.True(caps.SupportsKitty);
        Assert.True(caps.SupportsITerm2);
        Assert.True(caps.SupportsSixel);
        Assert.Equal(TerminalImageProtocol.Kitty, caps.Preferred);
    }

    [Fact]
    public void Kitty_RejectsNegativeCellSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            KittyGraphics.FromPng(EncodeTinyPng(), columns: -1)
        );
    }

    private static byte[] EncodeTinyPng() =>
        new Image(1, 1, [new Color(10, 20, 30)]).ToByteArray(ManagedFormats.Png);

    private static int CountOccurrences(string haystack, string needle)
    {
        var count = 0;
        for (var i = 0; (i = haystack.IndexOf(needle, i, StringComparison.Ordinal)) >= 0; i++)
            count++;
        return count;
    }
}
