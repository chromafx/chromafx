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

namespace ChromaFx.Core.Colors;

/// <summary>
/// OKLab color space (Björn Ottosson): perceptually uniform, <c>L</c> in [0, 1],
/// <c>A</c>/<c>B</c> roughly in [-0.5, 0.5] for displayable colors.
/// </summary>
/// <remarks>
/// Conversions go through linear sRGB (the library's canonical space), matching the
/// reference implementation matrices. Out-of-gamut values clamp on conversion to
/// <see cref="Color"/>.
/// </remarks>
/// <seealso cref="Oklch"/>
/// <seealso cref="CieLab"/>
public struct Oklab(double lightness, double aComponent, double bComponent)
    : IEquatable<Oklab>,
        IColorSpace
{
    /// <summary>
    /// Gets or sets lightness (0 = black, 1 = white).
    /// </summary>
    public double L = Math.Clamp(lightness, 0, 1);

    /// <summary>
    /// Gets or sets the green-red component.
    /// </summary>
    public double A = Math.Clamp(aComponent, -1, 1);

    /// <summary>
    /// Gets or sets the blue-yellow component.
    /// </summary>
    public double B = Math.Clamp(bComponent, -1, 1);

    /// <summary>
    /// The epsilon
    /// </summary>
    private const double Epsilon = 0.0001;

    /// <summary>
    /// Performs an implicit conversion from <see cref="Color"/> (sRGB) to <see cref="Oklab"/>.
    /// </summary>
    public static implicit operator Oklab(Color color)
    {
        var r = ToLinear(color.R);
        var g = ToLinear(color.G);
        var b = ToLinear(color.B);

        var l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        var m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        var s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);

        return new Oklab(
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s
        );
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="Oklab"/> to <see cref="Color"/> (sRGB,
    /// clamped to gamut).
    /// </summary>
    public static implicit operator Color(Oklab color)
    {
        var l = color.L + 0.3963377774 * color.A + 0.2158037573 * color.B;
        var m = color.L - 0.1055613458 * color.A - 0.0638541728 * color.B;
        var s = color.L - 0.0894841775 * color.A - 1.2914855480 * color.B;

        var l3 = l * l * l;
        var m3 = m * m * m;
        var s3 = s * s * s;

        return new Color(
            ToSrgb(4.0767416621 * l3 - 3.3077115913 * m3 + 0.2309699292 * s3),
            ToSrgb(-1.2684380046 * l3 + 2.6097574011 * m3 - 0.3413193965 * s3),
            ToSrgb(-0.0041960863 * l3 - 0.7034186147 * m3 + 1.7076147010 * s3)
        );
    }

    private static double ToLinear(byte value)
    {
        var n = value / 255.0;
        return n <= 0.04045 ? n / 12.92 : Math.Pow((n + 0.055) / 1.055, 2.4);
    }

    private static byte ToSrgb(double linear)
    {
        var n =
            linear <= 0.0031308
                ? 12.92 * linear
                : 1.055 * Math.Pow(linear, 1.0 / 2.4) - 0.055;
        return (byte)Math.Round(Math.Clamp(255.0 * n, 0, 255), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Implements the operator !=.
    /// </summary>
    public static bool operator !=(Oklab left, Oklab right) => !(left == right);

    /// <summary>
    /// Implements the operator ==.
    /// </summary>
    public static bool operator ==(Oklab left, Oklab right) => left.Equals(right);

    /// <inheritdoc />
    public override readonly bool Equals(object obj) => obj is Oklab other && Equals(other);

    /// <inheritdoc />
    public readonly bool Equals(Oklab other) =>
        Math.Abs(other.L - L) < Epsilon
        && Math.Abs(other.A - A) < Epsilon
        && Math.Abs(other.B - B) < Epsilon;

    /// <inheritdoc />
    public override readonly int GetHashCode()
    {
        var hash = L.GetHashCode();
        hash = ((hash << 5) + hash) ^ A.GetHashCode();
        return ((hash << 5) + hash) ^ B.GetHashCode();
    }

    /// <inheritdoc />
    public override readonly string ToString() => $"({L:#0.####},{A:#0.####},{B:#0.####})";
}
