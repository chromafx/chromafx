/*
 * Copyright 2017–2020 JaCraig
 * Modifications Copyright 2023–2026 Ho Tzin Mein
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

using System.Numerics;
using System.Runtime.InteropServices;

namespace ChromaFx.Core.Colors;

/// <summary>
/// Packed RGBA8 color (mutable for in-place span writes).
/// </summary>
/// <remarks>
/// Channel values are sRGB-encoded (IEC 61966-2-1, D65 reference white): this is the
/// canonical working space for the whole library. Non-sRGB ICC profiles are converted
/// to sRGB on decode; see <see cref="ImageMetadata.IccProfile"/>.
/// </remarks>
/// <seealso cref="IEquatable{Color}"/>
[StructLayout(LayoutKind.Explicit)]
public partial struct Color : IEquatable<Color>
{
    private static readonly float Epsilon = 0.01f;

    /// <summary>
    /// Packed RGBA as a little-endian <see cref="uint"/> (R in the low byte).
    /// </summary>
    [FieldOffset(0)]
    public uint Packed;

    /// <summary>Red channel.</summary>
    [FieldOffset(0)]
    public byte R;

    /// <summary>Green channel.</summary>
    [FieldOffset(1)]
    public byte G;

    /// <summary>Blue channel.</summary>
    [FieldOffset(2)]
    public byte B;

    /// <summary>Alpha channel.</summary>
    [FieldOffset(3)]
    public byte A;

    /// <summary>
    /// Initializes a new instance of the <see cref="Color"/> struct.
    /// </summary>
    public Color(byte r, byte g = 0, byte b = 0, byte a = 255)
    {
        Packed = 0;
        R = r;
        G = g;
        B = b;
        A = a;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Color"/> struct from a hex string
    /// (<c>#RGB</c>, <c>#RGBA</c>, <c>#RRGGBB</c>, or <c>#AARRGGBB</c>).
    /// </summary>
    /// <exception cref="ArgumentException">Hex value is not convertible</exception>
    public Color(string hex)
    {
        hex = hex.StartsWith("#", StringComparison.Ordinal) ? hex[1..] : hex;
        if (hex.Length == 3)
        {
            hex =
                "FF"
                + char.ToString(hex[0])
                + char.ToString(hex[0])
                + char.ToString(hex[1])
                + char.ToString(hex[1])
                + char.ToString(hex[2])
                + char.ToString(hex[2]);
        }
        if (hex.Length == 4)
        {
            hex =
                char.ToString(hex[0])
                + char.ToString(hex[0])
                + char.ToString(hex[1])
                + char.ToString(hex[1])
                + char.ToString(hex[2])
                + char.ToString(hex[2])
                + char.ToString(hex[3])
                + char.ToString(hex[3]);
        }
        if (hex.Length == 6)
        {
            hex = "FF" + hex;
        }
        if (hex.Length < 8)
        {
            throw new ArgumentException("Hex value is not convertible");
        }
        Packed = 0;
        R = Convert.ToByte(hex.Substring(2, 2), 16);
        G = Convert.ToByte(hex.Substring(4, 2), 16);
        B = Convert.ToByte(hex.Substring(6, 2), 16);
        A = Convert.ToByte(hex[..2], 16);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Color"/> struct.
    /// </summary>
    public Color(IReadOnlyList<byte> vector)
    {
        Packed = 0;
        R = vector[0];
        G = vector[1];
        B = vector[2];
        A = vector[3];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Color"/> struct from packed RGBA.
    /// </summary>
    public Color(uint packed)
    {
        R = 0;
        G = 0;
        B = 0;
        A = 0;
        Packed = packed;
    }

    /// <summary>
    /// Averages the specified colors.
    /// </summary>
    public static Color Average(Color color1, Color color2) => (color1 + color2) / 2;

    /// <summary>
    /// Performs an implicit conversion from <see cref="uint"/> to <see cref="Color"/>.
    /// </summary>
    public static implicit operator Color(uint color) => new(color);

    /// <summary>
    /// Performs an implicit conversion from <see cref="Color"/> to <see cref="uint"/>.
    /// </summary>
    public static implicit operator uint(Color color) => color.Packed;

    /// <summary>
    /// Performs an implicit conversion from <see cref="Color"/> to <see cref="Vector4"/>
    /// (channels normalized to 0–1).
    /// </summary>
    public static implicit operator Vector4(Color color) =>
        new(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);

    /// <summary>
    /// Performs an implicit conversion from <see cref="Vector4"/> to <see cref="Color"/>.
    /// </summary>
    public static implicit operator Color(Vector4 color)
    {
        color = Vector4.Clamp(color, Vector4.Zero, Vector4.One);
        return new Color(
            (byte)(color.X * 255f),
            (byte)(color.Y * 255f),
            (byte)(color.Z * 255f),
            (byte)(color.W * 255f)
        );
    }

    /// <inheritdoc cref="op_Subtraction(Color, Color)"/>
    public static Color operator -(Color color1, Color color2) =>
        new(
            (color1.R - color2.R).ToByte(),
            (color1.G - color2.G).ToByte(),
            (color1.B - color2.B).ToByte(),
            (color1.A - color2.A).ToByte()
        );

    /// <inheritdoc cref="op_Subtraction(Color, byte)"/>
    public static Color operator -(Color color1, byte factor) =>
        new(
            (color1.R - factor).ToByte(),
            (color1.G - factor).ToByte(),
            (color1.B - factor).ToByte(),
            (color1.A - factor).ToByte()
        );

    /// <inheritdoc cref="op_Subtraction(byte, Color)"/>
    public static Color operator -(byte factor, Color color1) =>
        new(
            (factor - color1.R).ToByte(),
            (factor - color1.G).ToByte(),
            (factor - color1.B).ToByte(),
            (factor - color1.A).ToByte()
        );

    /// <summary>Bitwise invert of packed RGBA.</summary>
    public static Color operator !(Color color) => new(uint.MaxValue - color.Packed);

    /// <summary>Inequality.</summary>
    public static bool operator !=(Color color1, Color color2) => !(color1 == color2);

    /// <summary>Per-channel modulo with a byte factor.</summary>
    public static Color operator %(Color color1, byte factor)
    {
        if (factor == 0)
            return new Color(color1.R, color1.G, color1.B, color1.A);
        var scaledFactor = factor / 255f;
        return new Color(
            (byte)(color1.R / 255f % scaledFactor * 255f),
            (byte)(color1.G / 255f % scaledFactor * 255f),
            (byte)(color1.B / 255f % scaledFactor * 255f),
            (byte)(color1.A / 255f % scaledFactor * 255f)
        );
    }

    /// <summary>Per-channel modulo with another color.</summary>
    public static Color operator %(Color color1, Color color2) =>
        new(
            color2.R == 0 ? color1.R : (byte)(color1.R / 255f % (color2.R / 255f) * 255f),
            color2.G == 0 ? color1.G : (byte)(color1.G / 255f % (color2.G / 255f) * 255f),
            color2.B == 0 ? color1.B : (byte)(color1.B / 255f % (color2.B / 255f) * 255f),
            color2.A == 0 ? color1.A : (byte)(color1.A / 255f % (color2.A / 255f) * 255f)
        );

    /// <summary>Per-channel multiply (normalized).</summary>
    public static Color operator *(Color color1, Color color2) =>
        new(
            (color1.R / 255f * (color2.R / 255f) * 255f).ToByte(),
            (color1.G / 255f * (color2.G / 255f) * 255f).ToByte(),
            (color1.B / 255f * (color2.B / 255f) * 255f).ToByte(),
            (color1.A / 255f * (color2.A / 255f) * 255f).ToByte()
        );

    /// <summary>Scale channels by a float factor.</summary>
    public static Color operator *(Color color1, float factor) =>
        new(
            (color1.R * factor).ToByte(),
            (color1.G * factor).ToByte(),
            (color1.B * factor).ToByte(),
            (color1.A * factor).ToByte()
        );

    /// <summary>Scale channels by a float factor.</summary>
    public static Color operator *(float factor, Color color1) => color1 * factor;

    /// <summary>Per-channel multiply by a byte factor (normalized).</summary>
    public static Color operator *(Color color1, byte factor)
    {
        var scaledFactor = factor / 255f;
        return new Color(
            (color1.R / 255f * scaledFactor * 255f).ToByte(),
            (color1.G / 255f * scaledFactor * 255f).ToByte(),
            (color1.B / 255f * scaledFactor * 255f).ToByte(),
            (color1.A / 255f * scaledFactor * 255f).ToByte()
        );
    }

    /// <summary>Per-channel multiply by a byte factor (normalized).</summary>
    public static Color operator *(byte factor, Color color1) => color1 * factor;

    /// <summary>Bitwise AND of packed values.</summary>
    public static Color operator &(Color color1, Color color2) =>
        new(color1.Packed & color2.Packed);

    /// <summary>Bitwise OR of packed values.</summary>
    public static Color operator |(Color color1, Color color2) =>
        new(color1.Packed | color2.Packed);

    /// <summary>Bitwise XOR of packed values.</summary>
    public static Color operator ^(Color color1, Color color2) =>
        new(color1.Packed ^ color2.Packed);

    /// <summary>Per-channel divide (normalized).</summary>
    public static Color operator /(Color color1, Color color2) =>
        new(
            color2.R == 0 ? color1.R : (color1.R / 255f / (color2.R / 255f) * 255f).ToByte(),
            color2.G == 0 ? color1.G : (color1.G / 255f / (color2.G / 255f) * 255f).ToByte(),
            color2.B == 0 ? color1.B : (color1.B / 255f / (color2.B / 255f) * 255f).ToByte(),
            color2.A == 0 ? color1.A : (color1.A / 255f / (color2.A / 255f) * 255f).ToByte()
        );

    /// <summary>Per-channel divide by a byte factor (normalized).</summary>
    public static Color operator /(Color color1, byte factor)
    {
        if (factor == 0)
            return new Color(color1.R, color1.G, color1.B, color1.A);
        var scaledFactor = factor / 255f;
        return new Color(
            (color1.R / 255f / scaledFactor * 255f).ToByte(),
            (color1.G / 255f / scaledFactor * 255f).ToByte(),
            (color1.B / 255f / scaledFactor * 255f).ToByte(),
            (color1.A / 255f / scaledFactor * 255f).ToByte()
        );
    }

    /// <summary>Scale channels by dividing by a float factor.</summary>
    public static Color operator /(Color color1, float factor)
    {
        if (Math.Abs(factor) < Epsilon)
            return new Color(color1.R, color1.G, color1.B, color1.A);
        return new Color(
            (color1.R / factor).ToByte(),
            (color1.G / factor).ToByte(),
            (color1.B / factor).ToByte(),
            (color1.A / factor).ToByte()
        );
    }

    /// <summary>Per-channel add.</summary>
    public static Color operator +(Color color1, Color color2) =>
        new(
            (color1.R + color2.R).ToByte(),
            (color1.G + color2.G).ToByte(),
            (color1.B + color2.B).ToByte(),
            (color1.A + color2.A).ToByte()
        );

    /// <summary>Add a byte to each channel.</summary>
    public static Color operator +(Color color1, byte factor) =>
        new(
            (color1.R + factor).ToByte(),
            (color1.G + factor).ToByte(),
            (color1.B + factor).ToByte(),
            (color1.A + factor).ToByte()
        );

    /// <summary>Add a byte to each channel.</summary>
    public static Color operator +(byte factor, Color color1) => color1 + factor;

    /// <summary>Equality.</summary>
    public static bool operator ==(Color color1, Color color2) => color1.Equals(color2);

    /// <summary>
    /// Returns a copy with each channel clamped to <paramref name="min"/>..<paramref name="max"/>.
    /// </summary>
    public readonly Color Clamp(byte min = 0, byte max = 255) =>
        new(
            Math.Clamp(R, min, max),
            Math.Clamp(G, min, max),
            Math.Clamp(B, min, max),
            Math.Clamp(A, min, max)
        );

    /// <inheritdoc />
    public readonly bool Equals(Color other) => other.Packed == Packed;

    /// <inheritdoc />
    public override readonly bool Equals(object obj) => obj is Color color && Equals(color);

    /// <inheritdoc />
    public override readonly int GetHashCode()
    {
        var hash = R.GetHashCode();
        hash = ComputeHash(hash, G);
        hash = ComputeHash(hash, B);
        return ComputeHash(hash, A);
    }

    /// <summary>
    /// Linearly interpolates toward <paramref name="color"/> by <paramref name="amount"/>.
    /// </summary>
    public readonly Color Lerp(Color color, float amount) =>
        new(R.Lerp(color.R, amount), G.Lerp(color.G, amount), B.Lerp(color.B, amount), A.Lerp(color.A, amount));

    /// <inheritdoc />
    public override readonly string ToString() => $"({R},{G},{B},{A})";

    private static int ComputeHash(int hash, byte component) =>
        ((hash << 5) + hash) ^ component.GetHashCode();
}
