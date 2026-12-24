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

using ChromaFx.Processing.Analysis;
using ChromaFx.Processing.Filters.Effects;
using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Filters.Convolution;
using Xunit;

namespace ChromaFx.Tests.Filters;

public class LightingMaskTests
{
    private static Image Gray(int w, int h, byte v)
    {
        var img = new Image(w, h);
        img.Fill(new Color(v, v, v, 255));
        return img;
    }

    private static Image Checker(int w, int h, int cell)
    {
        var img = new Image(w, h);
        for (var y = 0; y < h; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < w; x++)
                row[x] = ((x / cell) + (y / cell)) % 2 == 0 ? Color.White : Color.Black;
        }

        return img;
    }

    /// <summary>Gray background with a saturated red disc centered at (u, v).</summary>
    private static Image SubjectScene(int w, int h, float u, float v, float radius = 0.12f)
    {
        var img = Gray(w, h, 110);
        var shortSide = Math.Min(w, h);
        for (var y = 0; y < h; y++)
        {
            var row = img.GetRowSpan(y);
            for (var x = 0; x < w; x++)
            {
                var dx = (x + 0.5f - u * w) / shortSide;
                var dy = (y + 0.5f - v * h) / shortSide;
                if (dx * dx + dy * dy <= radius * radius)
                    row[x] = new Color(220, 40, 30, 255);
            }
        }

        return img;
    }

    [Fact]
    public void Spotlight_BrightensCenterAndDarkensCorners()
    {
        var img = Gray(400, 400, 128).Clone(ctx => ctx.Spotlight(1f, centerY: 0.4f), TestContext.Current.CancellationToken);
        Assert.True(img[200, 160].R > 150, $"center {img[200, 160].R}");
        Assert.True(img[2, 398].R < 80, $"corner {img[2, 398].R}");
    }

    [Fact]
    public void Spotlight_ZeroStrengthIsIdentityAndPreservesAlpha()
    {
        var src = Gray(32, 32, 90);
        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(src, src.Clone(ctx => ctx.Spotlight(0f), TestContext.Current.CancellationToken)));

        var translucent = new Image(16, 16);
        translucent.Fill(new Color(100, 100, 100, 40));
        translucent.Mutate(ctx => ctx.Spotlight(1f));
        Assert.Equal(40, translucent[8, 8].A);
    }

    [Fact]
    public void Spotlight_IsResolutionIndependent()
    {
        var small = Gray(120, 90, 128).Clone(ctx => ctx.Spotlight(0.8f, 0.3f, 0.6f), TestContext.Current.CancellationToken);
        var large = Gray(480, 360, 128).Clone(ctx => ctx.Spotlight(0.8f, 0.3f, 0.6f), TestContext.Current.CancellationToken);
        var downsized = large.Clone(ctx => ctx.Resize(120, 90, ResamplingFilter.Bilinear), TestContext.Current.CancellationToken);
        Assert.True(ImageSimilarity.MeanAbsDiff(small, downsized) < 1.5);
    }

    [Fact]
    public void Spotlight_AutoCenterFollowsSubject()
    {
        var scene = SubjectScene(160, 120, 0.78f, 0.3f);
        var lit = scene.Clone(ctx => ctx.Spotlight(1f, autoCenter: true), TestContext.Current.CancellationToken);
        // Background near the subject is brighter than background on the far side.
        Assert.True(lit[100, 36].R > lit[20, 100].R + 20, $"{lit[100, 36].R} vs {lit[20, 100].R}");
    }

    [Fact]
    public void Mask_RadialWeightsAndInvert()
    {
        var img = Gray(100, 100, 0);
        var mask = Mask.Radial(0.5f, 0.5f, 0.1f, 0.3f);
        Assert.Equal(1f, mask.GetWeight(img, 50, 50), 3);
        Assert.Equal(0f, mask.GetWeight(img, 0, 0), 3);
        Assert.Equal(0f, mask.Invert().GetWeight(img, 50, 50), 3);
        Assert.True(mask.Invert().Inverted);
    }

    [Fact]
    public void Mask_LinearRampsTopToBottom()
    {
        var img = Gray(10, 100, 0);
        var mask = Mask.Linear();
        Assert.True(mask.GetWeight(img, 5, 0) < 0.01f);
        Assert.True(mask.GetWeight(img, 5, 99) > 0.99f);
        Assert.Equal(0.5f, mask.GetWeight(img, 5, 50), 1);
    }

    [Fact]
    public void Mask_LumaTargetsHighlights()
    {
        var img = new Image(2, 1, [new Color(10, 10, 10, 255), new Color(250, 250, 250, 255)]);
        var mask = Mask.Luma(0.3f, 0.7f);
        Assert.Equal(0f, mask.GetWeight(img, 0, 0), 3);
        Assert.Equal(1f, mask.GetWeight(img, 1, 0), 3);
    }

    [Fact]
    public void Mask_FromImageStretchesAndUsesAlpha()
    {
        var maskImage = new Image(2, 1, [new Color(255, 255, 255, 255), new Color(255, 255, 255, 0)]);
        var mask = Mask.FromImage(maskImage);
        var target = Gray(10, 4, 0);
        Assert.Equal(1f, mask.GetWeight(target, 1, 2), 3);
        Assert.Equal(0f, mask.GetWeight(target, 8, 2), 3);
    }

    [Fact]
    public void MaskedFilter_AppliesOnlyWhereWeighted()
    {
        var src = Gray(64, 64, 100);
        var result = src.Clone(ctx => ctx.Apply(new Invert(), Mask.Linear(0f, 0.5f, 1f, 0.5f)), TestContext.Current.CancellationToken);
        Assert.True(result[0, 32].R < 105);
        Assert.True(result[63, 32].R > 150);
    }

    [Fact]
    public void MaskedFilter_NeighborhoodFilterHasNoSeamAtMaskEdge()
    {
        // Blur the right half via a hard image mask: pixels just inside the mask must be blurred using
        // their unmasked neighbors (the left half), not a clamped edge.
        var src = Checker(64, 32, 2);
        var maskImage = new Image(2, 1, [new Color(0, 0, 0, 255), new Color(255, 255, 255, 255)]);
        var masked = src.Clone(ctx => ctx.Apply(new BoxBlur(5), Mask.FromImage(maskImage)), TestContext.Current.CancellationToken);
        var fullBlur = src.Clone(ctx => ctx.BoxBlur(5), TestContext.Current.CancellationToken);

        for (var y = 0; y < 32; y++)
        {
            Assert.Equal(src[10, y], masked[10, y]);
            Assert.Equal(fullBlur[33, y], masked[33, y]);
        }
    }

    [Fact]
    public void MaskedFilter_ReportsWrappedFilterInfoAndRejectsResize()
    {
        IFilterInfo info = new MaskedFilter(new LumaNoise(seed: 1), Mask.Radial());
        Assert.True(info.UsesSeed);
        Assert.True(info.IsDeterministic);
        Assert.False(info.ChangesSize);

        var img = Gray(8, 8, 0);
        Assert.Throws<InvalidOperationException>(() =>
            new MaskedFilter(new Resize(4, 4, ResamplingFilter.NearestNeighbor), Mask.Radial()).Apply(img)
        );
    }

    [Fact]
    public void EstimateSubject_FindsOffCenterSubject()
    {
        var estimate = ImageAnalysis.EstimateSubject(SubjectScene(320, 240, 0.75f, 0.3f));
        Assert.InRange(estimate.CenterX, 0.65f, 0.85f);
        Assert.InRange(estimate.CenterY, 0.2f, 0.4f);
        Assert.True(estimate.Confidence > 0.5f, $"confidence {estimate.Confidence}");
    }

    [Fact]
    public void EstimateSubject_FlatImageIsCenteredWithZeroConfidence()
    {
        var estimate = ImageAnalysis.EstimateSubject(Gray(200, 100, 77));
        Assert.Equal(SubjectEstimate.Centered, estimate);
    }

    [Fact]
    public void EstimateSubject_IsDeterministicAndResolutionIndependent()
    {
        var a = ImageAnalysis.EstimateSubject(SubjectScene(200, 150, 0.3f, 0.65f));
        var b = ImageAnalysis.EstimateSubject(SubjectScene(200, 150, 0.3f, 0.65f));
        var large = ImageAnalysis.EstimateSubject(SubjectScene(1000, 750, 0.3f, 0.65f));
        Assert.Equal(a, b);
        Assert.InRange(large.CenterX - a.CenterX, -0.05f, 0.05f);
        Assert.InRange(large.CenterY - a.CenterY, -0.05f, 0.05f);
    }

    [Fact]
    public void EstimateSubject_SkinBoostPrefersSkinToneSubject()
    {
        // Two equally distinct discs: a skin-toned one on the left and a cyan one on the right.
        var img = Gray(300, 200, 120);
        void Disc(float u, float v, Color c)
        {
            for (var y = 0; y < 200; y++)
            for (var x = 0; x < 300; x++)
            {
                var dx = (x - u * 300) / 200f;
                var dy = (y - v * 200) / 200f;
                if (dx * dx + dy * dy <= 0.1f * 0.1f)
                    img.GetRowSpan(y)[x] = c;
            }
        }

        Disc(0.25f, 0.5f, new Color(224, 172, 140, 255));
        Disc(0.75f, 0.5f, new Color(40, 200, 220, 255));

        var boosted = ImageAnalysis.EstimateSubject(img, skinBoost: true);
        var plain = ImageAnalysis.EstimateSubject(img);
        Assert.True(boosted.CenterX < plain.CenterX, $"boosted {boosted.CenterX} plain {plain.CenterX}");
        Assert.True(boosted.CenterX < 0.4f, $"boosted {boosted.CenterX}");
    }

    [Fact]
    public void FiltersGuideSnippet_RunsAndIsDeterministic()
    {
        Image Run() =>
            Checker(160, 120, 10)
                .Clone(
                    ctx => ctx
                        .Spotlight(0.6f, autoCenter: true)
                        .Apply(
                            new Processing.Filters.Pipelines.GaussianBlur(6),
                            Mask.Radial(innerRadius: 0.25f, outerRadius: 0.6f).Invert()
                        )
                        .DustAndScratches(0.4f, 0.2f, seed: 7)
                        .DrawSevenSegment("'98 12 24", 24, 24, 28, Color.Orange, glow: 0.6f),
                    TestContext.Current.CancellationToken
                );

        Assert.Equal(0, ImageSimilarity.CountDifferingPixels(Run(), Run()));
    }
}
