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
/// OKLCH color space: polar form of <see cref="Oklab"/> (<c>L</c> in [0, 1],
/// <c>C</c> &gt;= 0, <c>H</c> hue angle in degrees, normalized to [0, 360)).
/// </summary>
/// <seealso cref="Oklab"/>
/// <seealso cref="Cielch"/>
public struct Oklch(double lightness, double chroma, double hue)
    : IEquatable<Oklch>,
        IColorSpace
{
    /// <summary>
    /// Gets or sets lightness (0 = black, 1 = white).
    /// </summary>
    public double L = Math.Clamp(lightness, 0, 1);

    /// <summary>
    /// Gets or sets chroma (0 = gray).
    /// </summary>
    public double C = Math.Max(0, chroma);

    /// <summary>
    /// Gets or sets hue in degrees, normalized to [0, 360).
    /// </summary>
    public double H = NormalizeHue(hue);

    /// <summary>
    /// The epsilon
    /// </summary>
    private const double Epsilon = 0.0001;

    /// <summary>
    /// Performs an implicit conversion from <see cref="Oklab"/> to <see cref="Oklch"/>.
    /// </summary>
    public static implicit operator Oklch(Oklab color)
    {
        var c = Math.Sqrt(color.A * color.A + color.B * color.B);
        // Achromatic colors (incl. matrix-residual grays, C ~ 1e-7) have no meaningful
        // hue; report 0. Matches the zero-chroma handling in Equals.
        var h = c < 1e-6 ? 0 : Math.Atan2(color.B, color.A) * 180.0 / Math.PI;
        return new Oklch(color.L, c, h);
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="Oklch"/> to <see cref="Oklab"/>.
    /// </summary>
    public static implicit operator Oklab(Oklch color)
    {
        var radians = color.H * Math.PI / 180.0;
        return new Oklab(
            color.L,
            Math.Cos(radians) * color.C,
            Math.Sin(radians) * color.C
        );
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="Color"/> (sRGB) to <see cref="Oklch"/>.
    /// </summary>
    public static implicit operator Oklch(Color color) => (Oklab)color;

    /// <summary>
    /// Performs an implicit conversion from <see cref="Oklch"/> to <see cref="Color"/> (sRGB,
    /// clamped to gamut).
    /// </summary>
    public static implicit operator Color(Oklch color) => (Oklab)color;

    private static double NormalizeHue(double hue)
    {
        var h = hue % 360.0;
        return h < 0 ? h + 360.0 : h;
    }

    /// <summary>
    /// Implements the operator !=.
    /// </summary>
    public static bool operator !=(Oklch left, Oklch right) => !(left == right);

    /// <summary>
    /// Implements the operator ==.
    /// </summary>
    public static bool operator ==(Oklch left, Oklch right) => left.Equals(right);

    /// <inheritdoc />
    public override readonly bool Equals(object obj) => obj is Oklch other && Equals(other);

    /// <inheritdoc />
    public readonly bool Equals(Oklch other)
    {
        if (Math.Abs(other.L - L) >= Epsilon || Math.Abs(other.C - C) >= Epsilon)
            return false;
        // Hue is meaningless at (near-)zero chroma, and wraps at 360/0.
        if (C < 1e-6 && other.C < 1e-6)
            return true;
        var dh = Math.Abs(other.H - H) % 360.0;
        return dh < Epsilon || dh > 360.0 - Epsilon;
    }

    /// <inheritdoc />
    public override readonly int GetHashCode()
    {
        // Hue contributes nothing at zero chroma; keep Equals/GetHashCode consistent there.
        var huePart = C < 1e-6 ? 0.0 : Math.Round(H, 3);
        var hash = L.GetHashCode();
        hash = ((hash << 5) + hash) ^ C.GetHashCode();
        return ((hash << 5) + hash) ^ huePart.GetHashCode();
    }

    /// <inheritdoc />
    public override readonly string ToString() => $"({L:#0.####},{C:#0.####},{H:#0.##})";
}
