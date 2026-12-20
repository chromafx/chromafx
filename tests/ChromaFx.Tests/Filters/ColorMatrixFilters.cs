using ChromaFx.Processing.Filters.ColorMatrix;
using ChromaFx.Processing.Filters.ColorMatrix.ColorBlindness;
using ChromaFx.Tests.BaseClasses;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class ColorMatrixFilters : FilterTestBaseClass
{
    public override string ExpectedDirectory => "./ExpectedResults/Filters/";

    public override string OutputDirectory => "./TestOutput/Filters/";

    public static readonly TheoryData<string, IFilter, Rectangle> Filters = new()
    {
        { "Alpha-50", new Alpha(.5f), default },
        { "BlackWhite", new BlackWhite(), default },
        { "BlueChannel", new BlueChannel(), default },
        { "Tritanopia", new Tritanopia(), default },
        { "Tritanomaly", new Tritanomaly(), default },
        { "Protanopia", new Protanopia(), default },
        { "Protanomaly", new Protanomaly(), default },
        { "Deuteranopia", new Deuteranopia(), default },
        { "Achromatomaly", new Achromatomaly(), default },
        { "Deuteranomaly", new Deuteranomaly(), default },
        { "Achromatopsia", new Achromatopsia(), default },
        { "Brightness-50", new Brightness(.5f), default },
        { "Brightness--50", new Brightness(-.5f), default },
        { "GreenChannel", new GreenChannel(), default },
        { "Grayscale601", new Grayscale601(), default },
        { "Grayscale709", new Grayscale709(), default },
        { "LomographMatrix", new LomographMatrix(), default },
        { "PolaroidMatrix", new PolaroidMatrix(), default },
        { "RedChannel", new RedChannel(), default },
        { "Contrast-50", new Contrast(1.5f), default },
        { "Contrast--50", new Contrast(0.5f), default },
        { "Hue-90", new Hue(90), default },
        { "Hue-180", new Hue(180), default },
        { "Hue-270", new Hue(270), default },
        { "Kodachrome", new Kodachrome(), default },
        { "Saturation-50", new Saturation(.5f), default },
        { "Saturation--50", new Saturation(-.5f), default },
        { "Sepia", new Sepia(), default },
        { "MatrixMultiplication", new PolaroidMatrix() * new Brightness(.1f), default },
        {
            "KelvinTint--CandleLight",
            new KelvinTint(KelvinTint.Presets.CandleLight),
            default
        },
        { "KelvinTint--Twilight", new KelvinTint(KelvinTint.Presets.Twilight), default },
        { "KelvinTint--Moonlight", new KelvinTint(KelvinTint.Presets.Moonlight), default },
        { "KelvinTint--SunAtNoon", new KelvinTint(KelvinTint.Presets.SunAtNoon), default },
        { "KelvinTint--CloudySky", new KelvinTint(KelvinTint.Presets.CloudySky), default },
        {
            "KelvinTint--OutdoorShade",
            new KelvinTint(KelvinTint.Presets.OutdoorShade),
            default
        },
        {
            "KelvinTint--ClearBlueSky",
            new KelvinTint(KelvinTint.Presets.ClearBlueSky),
            default
        },
        { "KelvinTint--15000", new KelvinTint(15000), default },
        { "KelvinTint--25000", new KelvinTint(25000), default },
        { "KelvinTint--40000", new KelvinTint(40000), default },
        { "Tint-Green", new Tint(0.5f), default },
        { "Tint-Magenta", new Tint(-0.5f), default },
        {
            "ColorMatrix",
            new ColorMatrix(
                new Matrix5x5(
                    1,
                    0,
                    1,
                    0,
                    0,
                    0,
                    .5f,
                    0,
                    0,
                    0,
                    2.5f,
                    -1,
                    -1,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0
                )
            ),
            default
        },
        { "Alpha-50-Partial", new Alpha(.5f), new Rectangle(100, 100, 500, 500) },
        { "BlackWhite-Partial", new BlackWhite(), new Rectangle(100, 100, 500, 500) },
        { "BlueChannel-Partial", new BlueChannel(), new Rectangle(100, 100, 500, 500) },
        { "Tritanopia-Partial", new Tritanopia(), new Rectangle(100, 100, 500, 500) },
        { "Tritanomaly-Partial", new Tritanomaly(), new Rectangle(100, 100, 500, 500) },
        { "Protanopia-Partial", new Protanopia(), new Rectangle(100, 100, 500, 500) },
        { "Protanomaly-Partial", new Protanomaly(), new Rectangle(100, 100, 500, 500) },
        { "Deuteranopia-Partial", new Deuteranopia(), new Rectangle(100, 100, 500, 500) },
        { "Achromatomaly-Partial", new Achromatomaly(), new Rectangle(100, 100, 500, 500) },
        { "Deuteranomaly-Partial", new Deuteranomaly(), new Rectangle(100, 100, 500, 500) },
        { "Achromatopsia-Partial", new Achromatopsia(), new Rectangle(100, 100, 500, 500) },
        { "Brightness-50-Partial", new Brightness(.5f), new Rectangle(100, 100, 500, 500) },
        { "Brightness--50-Partial", new Brightness(-.5f), new Rectangle(100, 100, 500, 500) },
        { "GreenChannel-Partial", new GreenChannel(), new Rectangle(100, 100, 500, 500) },
        { "Grayscale601-Partial", new Grayscale601(), new Rectangle(100, 100, 500, 500) },
        { "Grayscale709-Partial", new Grayscale709(), new Rectangle(100, 100, 500, 500) },
        { "Hue-90-Partial", new Hue(90), new Rectangle(100, 100, 500, 500) },
        { "Hue-180-Partial", new Hue(180), new Rectangle(100, 100, 500, 500) },
        { "Hue-270-Partial", new Hue(270), new Rectangle(100, 100, 500, 500) },
        { "Kodachrome-Partial", new Kodachrome(), new Rectangle(100, 100, 500, 500) },
        {
            "LomographMatrix-Partial",
            new LomographMatrix(),
            new Rectangle(100, 100, 500, 500)
        },
        {
            "PolaroidMatrix-Partial",
            new PolaroidMatrix(),
            new Rectangle(100, 100, 500, 500)
        },
        { "RedChannel-Partial", new RedChannel(), new Rectangle(100, 100, 500, 500) },
        { "Saturation-50-Partial", new Saturation(.5f), new Rectangle(100, 100, 500, 500) },
        { "Saturation--50-Partial", new Saturation(-.5f), new Rectangle(100, 100, 500, 500) },
        { "Sepia-Partial", new Sepia(), new Rectangle(100, 100, 500, 500) },
        {
            "MatrixMultiplication-Partial",
            new PolaroidMatrix() * new Brightness(.1f),
            new Rectangle(100, 100, 500, 500)
        },
        { "Contrast-50-Partial", new Contrast(1.5f), new Rectangle(100, 100, 500, 500) },
        { "Contrast--50-Partial", new Contrast(0.5f), new Rectangle(100, 100, 500, 500) },
        {
            "ColorMatrix-Partial",
            new ColorMatrix(
                new Matrix5x5(
                    1,
                    0,
                    1,
                    0,
                    0,
                    0,
                    .5f,
                    0,
                    0,
                    0,
                    2.5f,
                    -1,
                    -1,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0
                )
            ),
            new Rectangle(100, 100, 500, 500)
        },
    };

    [Theory]
    [MemberData(nameof(Filters))]
    public void Run(string name, IFilter filter, Rectangle target)
    {
        CheckCorrect(name, filter, target);
    }

    [Fact]
    public void Kodachrome_StrengthZero_IsIdentity()
    {
        var src = new Image(16, 16);
        src.Fill(new Color(120, 160, 200, 255));
        var dst = src.Clone();
        new Kodachrome(0f).Apply(dst);
        ImageSimilarity.AssertSimilar(src, dst, maxMeanAbsDiff: 0.0);
    }
}
