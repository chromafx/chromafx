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

using System.Buffers.Binary;
using ChromaFx.Core;
using ChromaFx.Core.Colors;

namespace ChromaFx.IO.Formats;

/// <summary>
/// Minimal ICC matrix/TRC profile handling: converts decoded pixels from a non-sRGB RGB
/// profile into the library's canonical sRGB space. This is intentionally <b>not</b> a full
/// color-management engine — LUT-based (A2B), CMYK, and malformed profiles are left untouched
/// (pixels and profile preserved) until full CMM support lands.
/// </summary>
internal static class IccSrgbConversion
{
    // D65 white (sRGB reference) and D50 white (ICC profile connection space), Y = 1 scale.
    private static readonly double[] WhiteD65 = [0.95047, 1.0, 1.08883];
    private static readonly double[] WhiteD50 = [0.9642, 1.0, 0.8249];

    // XYZ (D65) -> linear sRGB.
    private static readonly double[] XyzToLinearSrgb =
    [
        3.2404542, -1.5371385, -0.4985314,
        -0.9692660, 1.8760108, 0.0415560,
        0.0556434, -0.2040259, 1.0572252,
    ];

    // Bradford cone-response matrix and its inverse.
    private static readonly double[] Bradford =
    [
        0.8951, 0.2664, -0.1614,
        -0.7502, 1.7135, 0.0367,
        0.0389, -0.0685, 1.0296,
    ];
    private static readonly double[] BradfordInverse =
    [
        0.9869929, -0.1470543, 0.1599627,
        0.4323053, 0.5183603, 0.0492912,
        -0.0085287, 0.0400428, 0.9684867,
    ];

    private const double IdentityEpsilon = 0.002;
    private const int EncodeLutSize = 65536;

    /// <summary>
    /// If <paramref name="image"/> carries a convertible matrix/TRC RGB ICC profile, converts
    /// its pixels to sRGB and clears the profile. Profiles that already describe sRGB are
    /// cleared without touching pixels. Anything else is left exactly as-is.
    /// </summary>
    internal static void ConvertToSrgb(Image image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var profile = image.Metadata.IccProfile;
        if (profile is null || profile.Length < 132)
            return;
        if (!TryParse(profile, out var conversion))
            return;

        image.Metadata.IccProfile = null;
        if (conversion.IsIdentity)
            return;
        Apply(image, conversion);
    }

    private sealed class Conversion
    {
        public required double[] Matrix;
        public required float[][] DecodeLuts;
        public required bool IsIdentity;
    }

    private static bool TryParse(ReadOnlySpan<byte> profile, out Conversion conversion)
    {
        conversion = null;
        // Header: profile class @12, color space @16, PCS @20.
        if (!SigEquals(profile, 12, "mntr") && !SigEquals(profile, 12, "inpt"))
            return false;
        if (!SigEquals(profile, 16, "RGB "))
            return false;
        if (!SigEquals(profile, 20, "XYZ "))
            return false;

        var tagCount = BinaryPrimitives.ReadUInt32BigEndian(profile[128..]);
        if (tagCount == 0 || tagCount > 1024)
            return false;
        var tableEnd = 132 + (long)tagCount * 12;
        if (tableEnd > profile.Length)
            return false;

        byte[] whiteTag = null;
        byte[] redTag = null;
        byte[] greenTag = null;
        byte[] blueTag = null;
        byte[] redTrc = null;
        byte[] greenTrc = null;
        byte[] blueTrc = null;
        byte[] grayTrc = null;
        for (var i = 0; i < (int)tagCount; i++)
        {
            var entry = 132 + i * 12;
            var offset = BinaryPrimitives.ReadUInt32BigEndian(profile[(entry + 4)..]);
            var size = BinaryPrimitives.ReadUInt32BigEndian(profile[(entry + 8)..]);
            if (size == 0 || offset > profile.Length || size > profile.Length - offset)
                return false;
            var data = profile.Slice((int)offset, (int)size).ToArray();
            if (SigEquals(profile, entry, "wtpt"))
                whiteTag = data;
            else if (SigEquals(profile, entry, "rXYZ"))
                redTag = data;
            else if (SigEquals(profile, entry, "gXYZ"))
                greenTag = data;
            else if (SigEquals(profile, entry, "bXYZ"))
                blueTag = data;
            else if (SigEquals(profile, entry, "rTRC"))
                redTrc = data;
            else if (SigEquals(profile, entry, "gTRC"))
                greenTrc = data;
            else if (SigEquals(profile, entry, "bTRC"))
                blueTrc = data;
            else if (SigEquals(profile, entry, "kTRC"))
                grayTrc = data;
        }

        if (redTag is null || greenTag is null || blueTag is null)
            return false;
        redTrc ??= grayTrc;
        greenTrc ??= grayTrc;
        blueTrc ??= grayTrc;
        if (redTrc is null || greenTrc is null || blueTrc is null)
            return false;
        if (!TryReadXyz(redTag, out var rx, out var ry, out var rz)
            || !TryReadXyz(greenTag, out var gx, out var gy, out var gz)
            || !TryReadXyz(blueTag, out var bx, out var by, out var bz))
            return false;

        double[] sourceWhite = WhiteD50;
        if (whiteTag is not null && TryReadXyz(whiteTag, out var wx, out var wy, out var wz)
            && wy > 0)
            sourceWhite = [wx / wy, 1.0, wz / wy];

        // M columns are the profile primaries (already D50-adapted by the profile maker).
        double[] primaries =
        [
            rx, gx, bx,
            ry, gy, by,
            rz, gz, bz,
        ];
        var combined = Multiply(XyzToLinearSrgb, Multiply(BradfordAdaptation(sourceWhite), primaries));

        if (
            !TryBuildTrcLut(redTrc, out var lutR)
            || !TryBuildTrcLut(greenTrc, out var lutG)
            || !TryBuildTrcLut(blueTrc, out var lutB))
            return false;

        var isIdentity = IsNearIdentity(combined)
            && TrcMatchesSrgb(lutR)
            && TrcMatchesSrgb(lutG)
            && TrcMatchesSrgb(lutB);
        conversion = new Conversion
        {
            Matrix = combined,
            DecodeLuts = [lutR, lutG, lutB],
            IsIdentity = isIdentity,
        };
        return true;
    }

    private static void Apply(Image image, Conversion conversion)
    {
        var encodeLut = BuildEncodeLut();
        var m = conversion.Matrix;
        var lutR = conversion.DecodeLuts[0];
        var lutG = conversion.DecodeLuts[1];
        var lutB = conversion.DecodeLuts[2];
        for (var y = 0; y < image.Height; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 0; x < row.Length; x++)
            {
                var c = row[x];
                var r = lutR[c.R];
                var g = lutG[c.G];
                var b = lutB[c.B];
                row[x] = new Color(
                    EncodeLut(encodeLut, m[0] * r + m[1] * g + m[2] * b),
                    EncodeLut(encodeLut, m[3] * r + m[4] * g + m[5] * b),
                    EncodeLut(encodeLut, m[6] * r + m[7] * g + m[8] * b),
                    c.A
                );
            }
        }
    }

    private static byte EncodeLut(byte[] lut, double linear)
    {
        var index = (int)Math.Round(Math.Clamp(linear, 0, 1) * (EncodeLutSize - 1));
        return lut[index];
    }

    private static byte[] BuildEncodeLut()
    {
        var lut = new byte[EncodeLutSize];
        for (var i = 0; i < lut.Length; i++)
        {
            var linear = i / (double)(EncodeLutSize - 1);
            var encoded =
                linear <= 0.0031308
                    ? 12.92 * linear
                    : 1.055 * Math.Pow(linear, 1.0 / 2.4) - 0.055;
            lut[i] = (byte)Math.Round(Math.Clamp(255.0 * encoded, 0, 255));
        }

        return lut;
    }

    private static bool IsNearIdentity(double[] m)
    {
        for (var i = 0; i < 9; i++)
        {
            var expected = i % 4 == 0 ? 1.0 : 0.0;
            if (Math.Abs(m[i] - expected) > IdentityEpsilon)
                return false;
        }

        return true;
    }

    private static bool TrcMatchesSrgb(float[] lut)
    {
        for (var i = 0; i < 256; i++)
        {
            var n = i / 255.0;
            var srgb = n <= 0.04045 ? n / 12.92 : Math.Pow((n + 0.055) / 1.055, 2.4);
            if (Math.Abs(lut[i] - srgb) > IdentityEpsilon)
                return false;
        }

        return true;
    }

    private static double[] BradfordAdaptation(double[] sourceWhite)
    {
        var srcCone = MultiplyVector(Bradford, sourceWhite);
        var dstCone = MultiplyVector(Bradford, WhiteD65);
        var scale = new double[3];
        for (var i = 0; i < 3; i++)
            scale[i] = srcCone[i] == 0 ? 1.0 : dstCone[i] / srcCone[i];
        double[] scaledCone =
        [
            scale[0], 0, 0,
            0, scale[1], 0,
            0, 0, scale[2],
        ];
        return Multiply(BradfordInverse, Multiply(scaledCone, Bradford));
    }

    private static double[] Multiply(double[] a, double[] b)
    {
        var result = new double[9];
        for (var r = 0; r < 3; r++)
        {
            for (var c = 0; c < 3; c++)
            {
                result[r * 3 + c] =
                    a[r * 3] * b[c] + a[r * 3 + 1] * b[3 + c] + a[r * 3 + 2] * b[6 + c];
            }
        }

        return result;
    }

    private static double[] MultiplyVector(double[] m, double[] v)
    {
        return
        [
            m[0] * v[0] + m[1] * v[1] + m[2] * v[2],
            m[3] * v[0] + m[4] * v[1] + m[5] * v[2],
            m[6] * v[0] + m[7] * v[1] + m[8] * v[2],
        ];
    }

    private static bool SigEquals(ReadOnlySpan<byte> data, int offset, string expected)
    {
        if (offset + 4 > data.Length)
            return false;
        return data[offset] == (byte)expected[0]
            && data[offset + 1] == (byte)expected[1]
            && data[offset + 2] == (byte)expected[2]
            && data[offset + 3] == (byte)expected[3];
    }

    private static bool TryReadXyz(byte[] tag, out double x, out double y, out double z)
    {
        x = y = z = 0;
        // 'XYZ ' type: signature, reserved, then three s15Fixed16 values.
        if (tag.Length < 20 || !SigEquals(tag, 0, "XYZ "))
            return false;
        x = ReadS15Fixed16(tag, 8);
        y = ReadS15Fixed16(tag, 12);
        z = ReadS15Fixed16(tag, 16);
        return true;
    }

    private static double ReadS15Fixed16(byte[] data, int offset) =>
        BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset)) / 65536.0;

    private static bool TryBuildTrcLut(byte[] tag, out float[] lut)
    {
        lut = null;
        if (tag.Length < 12)
            return false;
        if (SigEquals(tag, 0, "curv"))
        {
            var count = BinaryPrimitives.ReadUInt32BigEndian(tag.AsSpan(8));
            if (count == 0)
            {
                lut = IdentityLut();
                return true;
            }

            if (count == 1)
            {
                if (tag.Length < 14)
                    return false;
                var gamma = BinaryPrimitives.ReadUInt16BigEndian(tag.AsSpan(12)) / 256.0;
                lut = BuildLut(v => Math.Pow(v, gamma));
                return true;
            }

            if (tag.Length < 12 + count * 2)
                return false;
            var entries = new double[count];
            for (var i = 0; i < (int)count; i++)
                entries[i] = BinaryPrimitives.ReadUInt16BigEndian(tag.AsSpan(12 + i * 2)) / 65535.0;
            lut = BuildLut(
                v =>
                {
                    var pos = v * (entries.Length - 1);
                    var lo = Math.Min((int)pos, entries.Length - 1);
                    var hi = Math.Min(lo + 1, entries.Length - 1);
                    var frac = pos - lo;
                    return entries[lo] + (entries[hi] - entries[lo]) * frac;
                }
            );
            return true;
        }

        if (SigEquals(tag, 0, "para"))
        {
            if (tag.Length < 12)
                return false;
            var functionType = BinaryPrimitives.ReadUInt16BigEndian(tag.AsSpan(8));
            var parameterCount = functionType switch
            {
                0 => 1,
                1 => 3,
                2 => 4,
                3 => 5,
                4 => 7,
                _ => -1,
            };
            if (parameterCount < 0 || tag.Length < 12 + parameterCount * 4)
                return false;
            var p = new double[parameterCount];
            for (var i = 0; i < parameterCount; i++)
                p[i] = ReadS15Fixed16(tag, 12 + i * 4);
            lut = BuildLut(
                v => functionType switch
                {
                    0 => Math.Pow(v, p[0]),
                    1 => v >= -p[2] / p[1] ? Math.Pow(p[1] * v + p[2], p[0]) : 0,
                    2 => v >= -p[2] / p[1] ? Math.Pow(p[1] * v + p[2], p[0]) + p[3] : p[3],
                    3 => v > p[4] ? Math.Pow(p[1] * v + p[2], p[0]) : p[3] * v,
                    _ => v > p[4]
                        ? Math.Pow(p[1] * v + p[2], p[0]) + p[5]
                        : p[3] * v + p[6],
                }
            );
            return true;
        }

        return false;
    }

    private static float[] IdentityLut()
    {
        var lut = new float[256];
        for (var i = 0; i < 256; i++)
            lut[i] = i / 255f;
        return lut;
    }

    private static float[] BuildLut(Func<double, double> trc)
    {
        var lut = new float[256];
        for (var i = 0; i < 256; i++)
            lut[i] = (float)Math.Clamp(trc(i / 255.0), 0, 1);
        return lut;
    }
}
