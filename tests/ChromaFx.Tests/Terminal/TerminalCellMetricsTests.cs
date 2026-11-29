using Xunit;

namespace ChromaFx.Tests.Terminal;

public class TerminalCellMetricsTests
{
    [Fact]
    public void Parse_CellSizeReport_Csi16()
    {
        Assert.True(
            TerminalCellMetrics.TryParseCellSizeReport("\u001b[6;20;10t", out var h, out var w)
        );
        Assert.Equal(20, h);
        Assert.Equal(10, w);
    }

    [Fact]
    public void Parse_WindowAndTextArea_DeriveAspect()
    {
        Assert.True(
            TerminalCellMetrics.TryParseWindowPixelReport(
                "\u001b[4;600;800t",
                out var winH,
                out var winW
            )
        );
        Assert.True(
            TerminalCellMetrics.TryParseTextAreaReport(
                "\u001b[8;30;80t",
                out var rows,
                out var cols
            )
        );
        Assert.Equal(600, winH);
        Assert.Equal(800, winW);
        Assert.Equal(30, rows);
        Assert.Equal(80, cols);
        Assert.Equal(10, winW / cols);
        Assert.Equal(20, winH / rows);
    }

    [Fact]
    public void Resolve_ExplicitAspectWins() =>
        Assert.Equal(1.25f, TerminalCellMetrics.ResolveCharacterAspect(1.25f));

    [Fact]
    public void Resolve_ZeroFallsBackToDefaultWhenUnprobed()
    {
        TerminalCellMetrics.ResetCache();
        // Under `dotnet test`, stdin is redirected so the live probe is skipped.
        Assert.Equal(
            TerminalCellMetrics.DefaultCharacterAspect,
            TerminalCellMetrics.ResolveCharacterAspect(0f)
        );
    }

    [Fact]
    public void ResolveAscii_AutoAppliesGlyphBias()
    {
        TerminalCellMetrics.ResetCache();
        Assert.Equal(
            TerminalCellMetrics.DefaultCharacterAspect * TerminalCellMetrics.AsciiGlyphAspectBias,
            TerminalCellMetrics.ResolveAsciiCharacterAspect(0f)
        );
        Assert.Equal(2f, TerminalCellMetrics.ResolveAsciiCharacterAspect(2f));
    }

    [Fact]
    public void Parse_RejectsWrongPrefix()
    {
        Assert.False(TerminalCellMetrics.TryParseCellSizeReport("\u001b[4;20;10t", out _, out _));
    }
}
