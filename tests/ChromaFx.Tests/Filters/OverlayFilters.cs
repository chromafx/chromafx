using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Tests.BaseClasses;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class OverlayFilters : FilterTestBaseClass
{
    public override string ExpectedDirectory => "./ExpectedResults/Filters/";

    public override string OutputDirectory => "./TestOutput/Filters/";

    private static Image Overlay500() =>
        Image.Load("./TestImages/Formats/Bmp/EncodingTest.bmp").Mutate(c => c.Resize(500, 500));

    public static readonly TheoryData<string, IFilter, Rectangle> Filters = new()
    {
        {
            "Blend-50",
            new Blend(Overlay500(), 0.5f),
            new Rectangle(100, 100, 500, 500)
        },
        {
            "Blend-Multiply",
            new Blend(Overlay500(), 0.75f, BlendMode.Multiply),
            new Rectangle(100, 100, 500, 500)
        },
        {
            "Blend-Screen",
            new Blend(Overlay500(), 0.75f, BlendMode.Screen),
            new Rectangle(100, 100, 500, 500)
        },
        {
            "Blend-Overlay",
            new Blend(Overlay500(), 0.75f, BlendMode.Overlay),
            new Rectangle(100, 100, 500, 500)
        },
        {
            "Blend-SoftLight",
            new Blend(Overlay500(), 0.75f, BlendMode.SoftLight),
            new Rectangle(100, 100, 500, 500)
        },
        { "Glow", new Glow(Color.Aqua, 0.4f, 0.4f), default },
        { "Vignette", new Vignette(Color.Aqua, 0.4f, 0.4f), default },
    };

    [Theory]
    [MemberData(nameof(Filters))]
    public void Run(string name, IFilter filter, Rectangle target)
    {
        CheckCorrect(name, filter, target);
    }

    [Fact]
    public void Vignette_WithInnerRadius_LeavesCenterUntouched()
    {
        var src = new Image(40, 40);
        src.Fill(new Color(180, 120, 90, 255));
        var centerBefore = src.GetRowSpan(20)[20];
        var dst = src.Clone();
        new Vignette(Color.Black, 0.85f, 0.85f, innerRadius: 0.5f).Apply(dst);
        Assert.Equal(centerBefore, dst.GetRowSpan(20)[20]);
    }

    [Fact]
    public void Mix_BlendsAndRejectsSizeChangingFilter()
    {
        var src = new Image(32, 24);
        src.Fill(new Color(40, 100, 200, 255));

        var zero = src.Clone();
        new Mix(new Invert(), 0f).Apply(zero);
        ImageSimilarity.AssertSimilar(src, zero, maxMeanAbsDiff: 0.0);

        var half = src.Clone();
        new Mix(new Invert(), 0.5f).Apply(half);
        Assert.True(ImageSimilarity.MeanAbsDiff(src, half) > 1.0);

        Assert.Throws<InvalidOperationException>(() =>
            new Mix(new Resize(10, 10, ResamplingFilter.Bilinear), 0.5f).Apply(src.Clone())
        );
    }
}
