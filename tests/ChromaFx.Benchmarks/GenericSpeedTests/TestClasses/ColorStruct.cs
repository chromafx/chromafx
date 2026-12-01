using System.Numerics;
using System.Runtime.InteropServices;
using ChromaFx.Core;

namespace ChromaFx.Benchmarks.GenericSpeedTests.TestClasses;

/// <summary>
/// Color struct
/// </summary>
/// <seealso cref="IEquatable{Color}"/>
[StructLayout(LayoutKind.Explicit)]
public struct ColorStruct : IEquatable<ColorStruct>
{
    [FieldOffset(0)]
    public int Packed;

    [FieldOffset(0)]
    public uint UPacked;

    [FieldOffset(0)]
    public byte R;

    [FieldOffset(1)]
    public byte G;

    [FieldOffset(2)]
    public byte B;

    [FieldOffset(3)]
    public byte A;

    /// <summary>
    /// Initializes a new instance of the <see cref="ColorStruct"/> struct.
    /// </summary>
    /// <param name="red">The red.</param>
    /// <param name="green">The green.</param>
    /// <param name="blue">The blue.</param>
    /// <param name="alpha">The alpha.</param>
    public ColorStruct(byte red, byte green = 0, byte blue = 0, byte alpha = 255)
        : this([red, green, blue, alpha]) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ColorStruct"/> struct.
    /// </summary>
    /// <param name="hex">The hexadecimal.</param>
    /// <exception cref="ArgumentException">Hex value is not convertible</exception>
    public ColorStruct(string hex)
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
        UPacked = 0;
        R = Convert.ToByte(hex.Substring(2, 2), 16);
        G = Convert.ToByte(hex.Substring(4, 2), 16);
        B = Convert.ToByte(hex.Substring(6, 2), 16);
        A = Convert.ToByte(hex[..2], 16);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ColorStruct"/> struct.
    /// </summary>
    /// <param name="vector">The vector.</param>
    public ColorStruct(byte[] vector)
    {
        Packed = 0;
        UPacked = 0;
        R = vector[0];
        G = vector[1];
        B = vector[2];
        A = vector[3];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ColorStruct"/> struct.
    /// </summary>
    /// <param name="data">The data.</param>
    public ColorStruct(int data)
    {
        R = 0;
        G = 0;
        B = 0;
        A = 0;
        UPacked = 0;
        Packed = data;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ColorStruct"/> struct.
    /// </summary>
    /// <param name="data">The data.</param>
    public ColorStruct(uint data)
    {
        R = 0;
        G = 0;
        B = 0;
        A = 0;
        Packed = 0;
        UPacked = data;
    }

    /// <summary>
    /// Averages the specified colors.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The average color</returns>
    public static ColorStruct Average(ColorStruct color1, ColorStruct color2)
    {
        return (color1 + color2) / 2;
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="Color"/> to <see cref="Vector3"/>.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The result of the conversion.</returns>
    public static implicit operator byte[](ColorStruct color)
    {
        return [color.R, color.G, color.B, color.A];
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="string"/> to <see cref="Color"/>.
    /// </summary>
    /// <param name="hex">The hexadecimal value.</param>
    /// <returns>The result of the conversion.</returns>
    public static implicit operator ColorStruct(string hex)
    {
        return new ColorStruct(hex);
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="ColorSpaces.Bgra"/> to <see cref="int"/>.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The result of the conversion.</returns>
    public static implicit operator ColorStruct(int color)
    {
        return new ColorStruct(color);
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="ColorSpaces.Bgra"/> to <see cref="int"/>.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The result of the conversion.</returns>
    public static implicit operator ColorStruct(uint color)
    {
        return new ColorStruct(color);
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="ColorSpaces.Bgra"/> to <see cref="int"/>.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The result of the conversion.</returns>
    public static implicit operator int(ColorStruct color)
    {
        return color.Packed;
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="Color"/> to <see cref="Vector4"/>.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The result of the conversion.</returns>
    public static implicit operator Vector4(ColorStruct color)
    {
        return new Vector4(
            color.R / 255f,
            color.G / 255f,
            color.B / 255f,
            color.A / 255f
        );
    }

    /// <summary>
    /// Implements the operator -.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator -(ColorStruct color1, ColorStruct color2)
    {
        return new ColorStruct(
            (byte)(color1.R - color2.R),
            (byte)(color1.G - color2.G),
            (byte)(color1.B - color2.B),
            (byte)(color1.A - color2.A)
        );
    }

    /// <summary>
    /// Implements the operator -.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator -(ColorStruct color1, byte factor)
    {
        return new ColorStruct(
            (byte)(color1.R - factor),
            (byte)(color1.G - factor),
            (byte)(color1.B - factor),
            (byte)(color1.A - factor)
        );
    }

    /// <summary>
    /// Implements the operator -.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator -(byte factor, ColorStruct color1)
    {
        return new ColorStruct(
            (byte)(factor - color1.R),
            (byte)(factor - color1.G),
            (byte)(factor - color1.B),
            (byte)(factor - color1.A)
        );
    }

    /// <summary>
    /// Implements the operator !.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator !(ColorStruct color)
    {
        return 255 - color;
    }

    /// <summary>
    /// Implements the operator !=.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The result of the operator.</returns>
    public static bool operator !=(ColorStruct color1, ColorStruct color2)
    {
        return !(color1 == color2);
    }

    /// <summary>
    /// Implements the operator %.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator %(ColorStruct color1, byte factor)
    {
        return new ColorStruct(
            (byte)(color1.R % factor),
            (byte)(color1.G % factor),
            (byte)(color1.B % factor),
            (byte)(color1.A % factor)
        );
    }

    /// <summary>
    /// Implements the operator %.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator %(ColorStruct color1, ColorStruct color2)
    {
        return new ColorStruct(
            (byte)(color1.R % color2.R),
            (byte)(color1.G % color2.G),
            (byte)(color1.B % color2.B),
            (byte)(color1.A % color2.A)
        );
    }

    /// <summary>
    /// Implements the operator *.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator *(ColorStruct color1, ColorStruct color2)
    {
        return new ColorStruct(
            (byte)(color1.R * color2.R),
            (byte)(color1.G * color2.G),
            (byte)(color1.B * color2.B),
            (byte)(color1.A * color2.A)
        );
    }

    /// <summary>
    /// Implements the operator *.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator *(ColorStruct color1, float factor)
    {
        return new ColorStruct(
            (byte)(color1.R * factor),
            (byte)(color1.G * factor),
            (byte)(color1.B * factor),
            (byte)(color1.A * factor)
        );
    }

    /// <summary>
    /// Implements the operator *.
    /// </summary>
    /// <param name="factor">The factor.</param>
    /// <param name="color1">The color1.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator *(float factor, ColorStruct color1)
    {
        return color1 * factor;
    }

    /// <summary>
    /// Implements the operator *.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator *(ColorStruct color1, byte factor)
    {
        return new ColorStruct(
            (byte)(color1.R * factor),
            (byte)(color1.G * factor),
            (byte)(color1.B * factor),
            (byte)(color1.A * factor)
        );
    }

    /// <summary>
    /// Implements the operator *.
    /// </summary>
    /// <param name="factor">The factor.</param>
    /// <param name="color1">The color1.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator *(byte factor, ColorStruct color1)
    {
        return color1 * factor;
    }

    /// <summary>
    /// Implements the operator /.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator /(ColorStruct color1, ColorStruct color2)
    {
        return new ColorStruct(
            (byte)(color1.R / color2.R),
            (byte)(color1.G / color2.G),
            (byte)(color1.B / color2.B),
            (byte)(color1.A / color2.A)
        );
    }

    /// <summary>
    /// Implements the operator /.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator /(ColorStruct color1, byte factor)
    {
        return new ColorStruct(
            (byte)(color1.R / factor),
            (byte)(color1.G / factor),
            (byte)(color1.B / factor),
            (byte)(color1.A / factor)
        );
    }

    /// <summary>
    /// Implements the operator /.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator /(ColorStruct color1, float factor)
    {
        return new ColorStruct(
            (byte)(color1.R / factor),
            (byte)(color1.G / factor),
            (byte)(color1.B / factor),
            (byte)(color1.A / factor)
        );
    }

    /// <summary>
    /// Implements the operator +.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator +(ColorStruct color1, ColorStruct color2)
    {
        return new ColorStruct(
            (byte)(color1.R + color2.R),
            (byte)(color1.G + color2.G),
            (byte)(color1.B + color2.B),
            (byte)(color1.A + color2.A)
        );
    }

    /// <summary>
    /// Implements the operator +.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator +(ColorStruct color1, byte factor)
    {
        return new ColorStruct(
            (byte)(color1.R + factor),
            (byte)(color1.G + factor),
            (byte)(color1.B + factor),
            (byte)(color1.A + factor)
        );
    }

    /// <summary>
    /// Implements the operator +.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The result of the operator.</returns>
    public static ColorStruct operator +(byte factor, ColorStruct color1)
    {
        return color1 + factor;
    }

    /// <summary>
    /// Implements the operator ==.
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The result of the operator.</returns>
    public static bool operator ==(ColorStruct color1, ColorStruct color2)
    {
        return color1.Equals(color2);
    }

    /// <summary>
    /// Clamps this instance.
    /// </summary>
    /// <param name="min">The minimum.</param>
    /// <param name="max">The maximum.</param>
    /// <returns>This</returns>
    public ColorStruct Clamp(byte min = 0, byte max = 255)
    {
        R = Math.Clamp(R, min, max);
        G = Math.Clamp(G, min, max);
        B = Math.Clamp(B, min, max);
        A = Math.Clamp(A, min, max);
        return this;
    }

    /// <summary>
    /// Indicates whether the current object is equal to another object of the same type.
    /// </summary>
    /// <param name="other">An object to compare with this object.</param>
    /// <returns>
    /// true if the current object is equal to the <paramref name="other"/> parameter; otherwise, false.
    /// </returns>
    public readonly bool Equals(ColorStruct other)
    {
        return other.A == A
            && other.R == R
            && other.G == G
            && other.B == B;
    }

    /// <summary>
    /// Determines whether the specified <see cref="object"/>, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="object"/> to compare with this instance.</param>
    /// <returns>
    /// <c>true</c> if the specified <see cref="object"/> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    public override readonly bool Equals(object obj)
    {
        return obj is ColorStruct @struct && Equals(@struct);
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures
    /// like a hash table.
    /// </returns>
    public override readonly int GetHashCode()
    {
        var hash = R.GetHashCode();
        hash = ComputeHash(hash, G);
        hash = ComputeHash(hash, B);
        return ComputeHash(hash, A);
    }

    /// <summary>
    /// Linearly interpolates a value to the destination based on the amount specified
    /// </summary>
    /// <param name="color">The color.</param>
    /// <param name="amount">The amount.</param>
    /// <returns>The resulting value</returns>
    public readonly ColorStruct Lerp(ColorStruct color, float amount)
    {
        return new ColorStruct(
            R.Lerp(color.R, amount),
            G.Lerp(color.G, amount),
            B.Lerp(color.B, amount),
            A.Lerp(color.A, amount)
        );
    }

    /// <summary>
    /// Returns a <see cref="string"/> that represents this instance.
    /// </summary>
    /// <returns>A <see cref="string"/> that represents this instance.</returns>
    public override readonly string ToString() => $"({R},{G},{B},{A})";

    /// <summary>
    /// Computes the hash.
    /// </summary>
    /// <param name="hash">The existing hash.</param>
    /// <param name="component">The component.</param>
    /// <returns>The resulting hash</returns>
    private static int ComputeHash(int hash, byte component)
    {
        return ((hash << 5) + hash) ^ component.GetHashCode();
    }
}
