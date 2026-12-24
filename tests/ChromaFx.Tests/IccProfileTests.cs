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
using ChromaFx.IO;
using ChromaFx.IO.Encoders;
using Xunit;

namespace ChromaFx.Tests;

/// <summary>
/// ICC profile preservation (opaque round-trip) and matrix/TRC decode→sRGB conversion,
/// using synthetic profiles built in <see cref="BuildMatrixProfile"/>.
/// </summary>
public class IccProfileTests
{
    // D50-adapted (Bradford) primaries, Y-scaled XYZ as stored in ICC matrix profiles.
    private static readonly double[][] SrgbPrimariesD50 =
    [
        [0.43601851, 0.22247510, 0.01392373],
        [0.38508566, 0.71690294, 0.09708182],
        [0.14306962, 0.06061770, 0.71406579],
    ];
    private static readonly double[][] AdobeRgbPrimariesD50 =
    [
        [0.60970994, 0.31109446, 0.01946925],
        [0.20525510, 0.62567293, 0.06088187],
        [0.14921270, 0.06321852, 0.74472169],
    ];
    private static readonly double[] WhiteD50 = [0.9642, 1.0, 0.8249];

    [Fact]
    public void MetadataIccProfile_ClonesDefensivelyAndAffectsIsEmpty()
    {
        var meta = new ImageMetadata();
        Assert.True(meta.IsEmpty);

        var bytes = new byte[] { 1, 2, 3, 4 };
        meta.IccProfile = bytes;
        bytes[0] = 99;
        Assert.False(meta.IsEmpty);
        Assert.Equal(1, meta.IccProfile[0]);

        var copy = meta.Clone();
        copy.IccProfile[0] = 42;
        Assert.Equal(1, meta.IccProfile[0]);
    }

    [Fact]
    public void Png_RoundTripsOpaqueIccProfile()
    {
        var profile = OpaqueBytes(512);
        var image = Solid(8, 8, new Color(10, 20, 30, 255));
        image.Metadata.IccProfile = profile;

        var loaded = RoundTrip(image, new PngEncoder());
        Assert.Equal(profile, loaded.Metadata.IccProfile);
    }

    [Fact]
    public void Jpeg_RoundTripsLargeIccProfileChunked()
    {
        // > APP2 segment capacity: forces ICC_PROFILE chunk sequencing.
        var profile = OpaqueBytes(200_000);
        var image = Solid(8, 8, new Color(10, 20, 30, 255));
        image.Metadata.IccProfile = profile;

        var loaded = RoundTrip(image, new JpegEncoder { Quality = 90 });
        Assert.Equal(profile, loaded.Metadata.IccProfile);
    }

    [Fact]
    public void Tiff_RoundTripsOpaqueIccProfile()
    {
        var profile = OpaqueBytes(1024);
        var image = Solid(8, 8, new Color(10, 20, 30, 255));
        image.Metadata.IccProfile = profile;

        var loaded = RoundTrip(image, new TiffEncoder());
        Assert.Equal(profile, loaded.Metadata.IccProfile);
    }

    [Fact]
    public void Png_MalformedMatrixProfile_IsPreservedUntouched()
    {
        // Header claims a matrix RGB profile but the tag table is bogus: converter must
        // pass pixels and profile through rather than failing the decode.
        var profile = new byte[256];
        "mntr"u8.CopyTo(profile.AsSpan(12));
        "RGB "u8.CopyTo(profile.AsSpan(16));
        "XYZ "u8.CopyTo(profile.AsSpan(20));
        BinaryPrimitives.WriteUInt32BigEndian(profile.AsSpan(128), 9999);
        var image = Solid(4, 1, new Color(64, 128, 192, 255));
        image.Metadata.IccProfile = profile;

        var loaded = RoundTrip(image, new PngEncoder());
        Assert.Equal(profile, loaded.Metadata.IccProfile);
        Assert.Equal(new Color(64, 128, 192, 255), loaded.GetRowSpan(0)[0]);
    }

    [Fact]
    public void Png_AdobeRgbProfile_ConvertsToSrgbAndClearsProfile()
    {
        var image = new Image(3, 1);
        image.GetRowSpan(0)[0] = new Color(64, 128, 192, 255);
        image.GetRowSpan(0)[1] = new Color(30, 200, 90, 200);
        image.GetRowSpan(0)[2] = new Color(128, 128, 128, 255);
        image.Metadata.IccProfile = BuildMatrixProfile(AdobeRgbPrimariesD50, gamma: 2.2);

        var loaded = RoundTrip(image, new PngEncoder());

        Assert.Null(loaded.Metadata.IccProfile);
        // Independently computed via the AdobeRGB (D65) matrix + inverse sRGB matrix.
        AssertColorClose(new Color(0, 129, 196), loaded.GetRowSpan(0)[0]);
        AssertColorClose(new Color(0, 201, 80), loaded.GetRowSpan(0)[1]);
        AssertColorClose(new Color(129, 129, 129), loaded.GetRowSpan(0)[2]);
        Assert.Equal(200, loaded.GetRowSpan(0)[1].A);
    }

    [Fact]
    public void Tiff_AdobeRgbProfile_ConvertsToSrgbAndClearsProfile()
    {
        var image = Solid(2, 1, new Color(64, 128, 192, 255));
        image.GetRowSpan(0)[1] = new Color(30, 200, 90, 255);
        image.Metadata.IccProfile = BuildMatrixProfile(AdobeRgbPrimariesD50, gamma: 2.2);

        var loaded = RoundTrip(image, new TiffEncoder());

        Assert.Null(loaded.Metadata.IccProfile);
        AssertColorClose(new Color(0, 129, 196), loaded.GetRowSpan(0)[0]);
        AssertColorClose(new Color(0, 201, 80), loaded.GetRowSpan(0)[1]);
    }

    [Fact]
    public void Png_SrgbProfile_ClearsProfileWithoutTouchingPixels()
    {
        var image = new Image(2, 1);
        image.GetRowSpan(0)[0] = new Color(12, 34, 56, 255);
        image.GetRowSpan(0)[1] = new Color(250, 5, 99, 128);
        image.Metadata.IccProfile = BuildMatrixProfile(SrgbPrimariesD50, srgbParametric: true);

        var loaded = RoundTrip(image, new PngEncoder());

        Assert.Null(loaded.Metadata.IccProfile);
        Assert.Equal(new Color(12, 34, 56, 255), loaded.GetRowSpan(0)[0]);
        Assert.Equal(new Color(250, 5, 99, 128), loaded.GetRowSpan(0)[1]);
    }

    private static Image Solid(int width, int height, Color color)
    {
        var image = new Image(width, height);
        image.Fill(color);
        return image;
    }

    private static Image RoundTrip(Image image, IImageEncoder encoder)
    {
        using var ms = new MemoryStream();
        image.Save(ms, encoder);
        return Image.Load(ms.ToArray());
    }

    private static byte[] OpaqueBytes(int length)
    {
        var bytes = new byte[length];
        var state = 0x12345678u;
        for (var i = 0; i < bytes.Length; i++)
        {
            state = state * 1664525u + 1013904223u;
            bytes[i] = (byte)(state >> 24);
        }

        // Keep the header signature non-matrix so the converter passes it through opaquely.
        "xxxx"u8.CopyTo(bytes.AsSpan(12));
        return bytes;
    }

    private static void AssertColorClose(Color expected, Color actual)
    {
        Assert.True(
            Math.Abs(expected.R - actual.R) <= 2,
            $"R: expected {expected.R}, actual {actual.R}"
        );
        Assert.True(
            Math.Abs(expected.G - actual.G) <= 2,
            $"G: expected {expected.G}, actual {actual.G}"
        );
        Assert.True(
            Math.Abs(expected.B - actual.B) <= 2,
            $"B: expected {expected.B}, actual {actual.B}"
        );
    }

    /// <summary>
    /// Builds a minimal ICC matrix profile: 'mntr'/'RGB '/'XYZ ' header, wtpt + rXYZ/gXYZ/bXYZ
    /// tags (D50-adapted primaries), and curve TRCs (gamma) or the sRGB parametric curve.
    /// </summary>
    private static byte[] BuildMatrixProfile(
        double[][] primaries,
        double gamma = 0,
        bool srgbParametric = false
    )
    {
        var trc = srgbParametric
            ? ParametricTrcTag(
                functionType: 3,
                parameters: [2.4, 1.0 / 1.055, 0.055 / 1.055, 1.0 / 12.92, 0.04045]
            )
            : CurveGammaTag(gamma);

        var tags = new List<(string Sig, byte[] Data)>
        {
            ("wtpt", XyzTag(WhiteD50)),
            ("rXYZ", XyzTag(primaries[0])),
            ("gXYZ", XyzTag(primaries[1])),
            ("bXYZ", XyzTag(primaries[2])),
            ("rTRC", trc),
            ("gTRC", trc),
            ("bTRC", trc),
        };

        var headerSize = 128;
        var tableSize = 4 + tags.Count * 12;
        var offsets = new int[tags.Count];
        var at = headerSize + tableSize;
        for (var i = 0; i < tags.Count; i++)
        {
            offsets[i] = at;
            at += tags[i].Data.Length;
        }

        var profile = new byte[at];
        BinaryPrimitives.WriteUInt32BigEndian(profile.AsSpan(0), (uint)at);
        BinaryPrimitives.WriteUInt32BigEndian(profile.AsSpan(8), 0x04300000); // version 4.3
        "mntr"u8.CopyTo(profile.AsSpan(12));
        "RGB "u8.CopyTo(profile.AsSpan(16));
        "XYZ "u8.CopyTo(profile.AsSpan(20));
        "acsp"u8.CopyTo(profile.AsSpan(36));
        BinaryPrimitives.WriteUInt32BigEndian(profile.AsSpan(64), 1); // relative colorimetric
        WriteXyzAt(profile, 68, WhiteD50); // PCS illuminant
        BinaryPrimitives.WriteUInt32BigEndian(profile.AsSpan(128), (uint)tags.Count);
        for (var i = 0; i < tags.Count; i++)
        {
            var entry = 132 + i * 12;
            System.Text.Encoding.ASCII.GetBytes(tags[i].Sig).CopyTo(profile.AsSpan(entry));
            BinaryPrimitives.WriteUInt32BigEndian(
                profile.AsSpan(entry + 4),
                (uint)offsets[i]
            );
            BinaryPrimitives.WriteUInt32BigEndian(
                profile.AsSpan(entry + 8),
                (uint)tags[i].Data.Length
            );
            tags[i].Data.CopyTo(profile.AsSpan(offsets[i]));
        }

        return profile;
    }

    private static byte[] XyzTag(double[] xyz)
    {
        var tag = new byte[20];
        "XYZ "u8.CopyTo(tag);
        WriteXyzAt(tag, 8, xyz);
        return tag;
    }

    private static void WriteXyzAt(byte[] target, int offset, double[] xyz)
    {
        for (var i = 0; i < 3; i++)
        {
            BinaryPrimitives.WriteInt32BigEndian(
                target.AsSpan(offset + i * 4),
                (int)Math.Round(xyz[i] * 65536.0)
            );
        }
    }

    private static byte[] CurveGammaTag(double gamma)
    {
        var tag = new byte[14];
        "curv"u8.CopyTo(tag);
        BinaryPrimitives.WriteUInt32BigEndian(tag.AsSpan(8), 1);
        BinaryPrimitives.WriteUInt16BigEndian(tag.AsSpan(12), (ushort)Math.Round(gamma * 256));
        return tag;
    }

    private static byte[] ParametricTrcTag(ushort functionType, double[] parameters)
    {
        var tag = new byte[12 + parameters.Length * 4];
        "para"u8.CopyTo(tag);
        BinaryPrimitives.WriteUInt16BigEndian(tag.AsSpan(8), functionType);
        for (var i = 0; i < parameters.Length; i++)
        {
            BinaryPrimitives.WriteInt32BigEndian(
                tag.AsSpan(12 + i * 4),
                (int)Math.Round(parameters[i] * 65536.0)
            );
        }

        return tag;
    }
}
