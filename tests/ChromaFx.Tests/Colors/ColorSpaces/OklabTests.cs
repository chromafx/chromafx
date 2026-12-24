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

using ChromaFx.Core.Colors;
using Xunit;

namespace ChromaFx.Tests.Colors.ColorSpaces;

public class OklabTests
{
    // Reference values from Björn Ottosson's OKLab implementation / CSS Color 4 examples.
    [Theory]
    [InlineData(255, 255, 255, 1.0, 0.0, 0.0)]
    [InlineData(0, 0, 0, 0.0, 0.0, 0.0)]
    [InlineData(255, 0, 0, 0.627955, 0.224863, 0.125846)]
    [InlineData(0, 255, 0, 0.866441, -0.233888, 0.179498)]
    [InlineData(0, 0, 255, 0.452014, -0.032457, -0.311528)]
    public void ColorToOklab_MatchesReference(
        byte r, byte g, byte b, double l, double a, double bl
    )
    {
        var lab = (Oklab)new Core.Colors.Color(r, g, b);
        Assert.Equal(l, lab.L, tolerance: 1e-5);
        Assert.Equal(a, lab.A, tolerance: 1e-5);
        Assert.Equal(bl, lab.B, tolerance: 1e-5);
    }

    [Fact]
    public void RedToOklch_MatchesReference()
    {
        var lch = (Oklch)new Core.Colors.Color(255, 0, 0);
        Assert.Equal(0.627955, lch.L, tolerance: 1e-5);
        Assert.Equal(0.257683, lch.C, tolerance: 1e-5);
        Assert.Equal(29.2339, lch.H, tolerance: 1e-3);
    }

    [Theory]
    [InlineData(255, 0, 0)]
    [InlineData(12, 34, 56)]
    [InlineData(200, 150, 30)]
    [InlineData(128, 128, 128)]
    [InlineData(5, 250, 90)]
    public void ColorRoundTripsThroughOklabAndOklch(byte r, byte g, byte b)
    {
        var original = new Core.Colors.Color(r, g, b);
        var viaLab = (Core.Colors.Color)(Oklab)original;
        var viaLch = (Core.Colors.Color)(Oklch)original;
        AssertChannelClose(original, viaLab);
        AssertChannelClose(original, viaLch);
    }

    [Fact]
    public void OklchNormalizesHue()
    {
        Assert.Equal(330.0, new Oklch(0.5, 0.1, -30).H);
        Assert.Equal(15.0, new Oklch(0.5, 0.1, 735).H);
        Assert.Equal(0.0, new Oklch(0.5, 0.1, 360).H);
    }

    [Fact]
    public void AchromaticOklchHasZeroHue()
    {
        var lch = (Oklch)new Core.Colors.Color(128, 128, 128);
        Assert.True(lch.C < 1e-6);
        Assert.Equal(0.0, lch.H);
    }

    [Fact]
    public void OklabClampsComponents()
    {
        var lab = new Oklab(2.0, -3, 3);
        Assert.Equal(1.0, lab.L);
        Assert.Equal(-1.0, lab.A);
        Assert.Equal(1.0, lab.B);
    }

    private static void AssertChannelClose(Core.Colors.Color expected, Core.Colors.Color actual)
    {
        Assert.True(Math.Abs(expected.R - actual.R) <= 1, $"R {expected.R} vs {actual.R}");
        Assert.True(Math.Abs(expected.G - actual.G) <= 1, $"G {expected.G} vs {actual.G}");
        Assert.True(Math.Abs(expected.B - actual.B) <= 1, $"B {expected.B} vs {actual.B}");
    }
}
