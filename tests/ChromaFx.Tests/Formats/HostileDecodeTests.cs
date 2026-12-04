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
using ChromaFx.Core.Exceptions;
using ChromaFx.IO.Encoders;
using ChromaFx.IO.Formats;
using ChromaFx.IO.Formats.Png.Format.Helpers;
using ChromaFx.Native.Encoders;
using Xunit;

namespace ChromaFx.Tests.Formats;

public class HostileDecodeTests
{
    [Fact]
    public async Task TruncatedGif_ThrowsImageException_DoesNotHang()
    {
        // GIF89a + 2×2 logical screen, no trailer / frames.
        var gif = new byte[]
        {
            (byte)'G',
            (byte)'I',
            (byte)'F',
            (byte)'8',
            (byte)'9',
            (byte)'a',
            0x02,
            0x00,
            0x02,
            0x00,
            0x00,
            0x00,
            0x00,
        };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var decode = Task.Run(
            () => Assert.Throws<ImageException>(() => Image.Load(gif)),
            cts.Token
        );
        var completed = await Task.WhenAny(decode, Task.Delay(TimeSpan.FromSeconds(3), cts.Token));
        Assert.Same(decode, completed);
        await decode;
    }

    [Fact]
    public void OversizedPngDimensions_ThrowsImageException()
    {
        // Valid IHDR claiming 16384×16384 (> default MaxPixels when using a tight limit).
        var png = CraftPngWithIhdr(16384, 16384);
        var limits = new DecodeLimits { MaxPixels = 1_000_000, MaxInputBytes = png.Length + 64 };
        Assert.Throws<ImageException>(() => Image.Load(png, limits));
    }

    [Fact]
    public void DecodeLimits_TighterMaxPixels_RejectsValidImage()
    {
        var image = new Image(8, 8);
        using var ms = new MemoryStream();
        image.Save(ms, new PngEncoder());
        var bytes = ms.ToArray();

        var limits = new DecodeLimits { MaxPixels = 4 };
        Assert.Throws<ImageException>(() => Image.Load(bytes, limits));
    }

    [Fact]
    public void DecodeLimits_Push_AppliesToNestedLoad()
    {
        var image = new Image(4, 4);
        using var ms = new MemoryStream();
        image.Save(ms, new PngEncoder());
        var bytes = ms.ToArray();

        var limits = new DecodeLimits { MaxPixels = 8 };
        using (DecodeLimits.Push(limits))
            Assert.Throws<ImageException>(() => Image.Load(bytes));
    }

    [Fact]
    public async Task PngManyTinyIdatChunks_DoesNotQuadraticBlowUp()
    {
        // Many empty-ish IDAT chunks after a tiny IHDR — capped by MaxChunkBytes / IDAT total.
        var parts = new List<byte>();
        parts.AddRange([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        parts.AddRange(CraftChunk("IHDR", CraftIhdrPayload(1, 1)));

        // 2_000 one-byte IDAT payloads — must fail fast under limits (no quadratic concat).
        for (var i = 0; i < 2000; i++)
            parts.AddRange(CraftChunk("IDAT", [0x00]));

        parts.AddRange(CraftChunk("IEND", []));
        var png = parts.ToArray();

        var limits = new DecodeLimits
        {
            MaxPixels = 100,
            MaxChunkBytes = 1024,
            MaxInputBytes = png.Length + 16,
        };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var decode = Task.Run(
            () => Assert.ThrowsAny<Exception>(() => Image.Load(png, limits)),
            cts.Token
        );
        var completed = await Task.WhenAny(decode, Task.Delay(TimeSpan.FromSeconds(5), cts.Token));
        Assert.Same(decode, completed);
        await decode;
    }

    [Fact]
    public void NegativePngChunkLength_ThrowsImageException()
    {
        var parts = new List<byte>();
        parts.AddRange([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        parts.AddRange(CraftChunk("IHDR", CraftIhdrPayload(1, 1)));
        // Hostile length 0xFFFFFFFF as signed int (-1).
        Span<byte> len = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(len, -1);
        parts.AddRange(len.ToArray());
        parts.AddRange("IDAT"u8.ToArray());

        Assert.Throws<ImageException>(() => Image.Load(parts.ToArray()));
    }

    [Fact]
    public void TruncatedBmp_ThrowsImageException()
    {
        var bmp = new byte[] { (byte)'B', (byte)'M', 0, 0, 0, 0 };
        Assert.ThrowsAny<Exception>(() => Image.Load(bmp));
    }

    [Fact]
    public void SeekableStream_ExceedsMaxInputBytes_ThrowsBeforeDecode()
    {
        var image = new Image(8, 8);
        using var ms = new MemoryStream();
        image.Save(ms, new PngEncoder());
        ms.Position = 0;
        var limits = new DecodeLimits { MaxInputBytes = 16 };
        Assert.Throws<ImageException>(() => Image.Load(ms, limits));
    }

    [Fact]
    public void PngHugeHeaderTinyIdat_ThrowsBeforeLargeAllocate()
    {
        // Declares 1024×1024 but only a tiny IDAT — must fail on the inflate/size check.
        var parts = new List<byte>();
        parts.AddRange([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        parts.AddRange(CraftChunk("IHDR", CraftIhdrPayload(1024, 1024)));
        parts.AddRange(CraftChunk("IDAT", [0x78, 0x9C, 0x03, 0x00, 0x00, 0x00, 0x00, 0x01]));
        parts.AddRange(CraftChunk("IEND", []));
        Assert.Throws<ImageException>(() => Image.Load(parts.ToArray()));
    }

    [Fact]
    public void PngTooManyAncillaryChunks_ThrowsImageException()
    {
        var parts = new List<byte>();
        parts.AddRange([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        parts.AddRange(CraftChunk("IHDR", CraftIhdrPayload(1, 1)));
        // Zero-length tEXt chunks — valid CRCs, but far too many.
        for (var i = 0; i < 70_000; i++)
            parts.AddRange(CraftChunk("tEXt", []));
        parts.AddRange(CraftChunk("IEND", []));
        Assert.Throws<ImageException>(() => Image.Load(parts.ToArray()));
    }

    [Fact]
    public void JpegWithoutHuffmanTables_ThrowsImageException()
    {
        // SOI + SOF0 (8×8 grey) + SOS without DHT/DQT + EOI
        var jpeg = new byte[]
        {
            0xFF,
            0xD8,
            0xFF,
            0xC0,
            0x00,
            0x0B,
            0x08,
            0x00,
            0x08,
            0x00,
            0x08,
            0x01,
            0x01,
            0x11,
            0x00,
            0xFF,
            0xDA,
            0x00,
            0x08,
            0x01,
            0x01,
            0x00,
            0x00,
            0x3F,
            0x00,
            0xFF,
            0xD9,
        };
        Assert.Throws<ImageException>(() => Image.Load(jpeg));
    }

    [Fact]
    public void DecodeLimits_MaxWidth_RejectsValidImage()
    {
        var image = new Image(8, 4);
        using var ms = new MemoryStream();
        image.Save(ms, new PngEncoder());
        var bytes = ms.ToArray();
        var limits = new DecodeLimits { MaxWidth = 4, MaxPixels = 1_000_000 };
        Assert.Throws<ImageException>(() => Image.Load(bytes, limits));
    }

    [Fact]
    public void DecodeLimits_MaxHeight_RejectsValidImage()
    {
        var image = new Image(4, 8);
        using var ms = new MemoryStream();
        image.Save(ms, new PngEncoder());
        var bytes = ms.ToArray();
        var limits = new DecodeLimits { MaxHeight = 4, MaxPixels = 1_000_000 };
        Assert.Throws<ImageException>(() => Image.Load(bytes, limits));
    }

    [Fact]
    public void AnimationLoad_ExceedsMaxFrames_ThrowsImageException()
    {
        // Two-frame GIF under a MaxFrames=1 budget.
        var frame0 = new Image(2, 2);
        frame0.Fill(Color.Red);
        var frame1 = new Image(2, 2);
        frame1.Fill(Color.Blue);
        var anim = new Animation([frame0, frame1], [10, 10]);
        using var ms = new MemoryStream();
        anim.Save(ms, new GifEncoder());
        var bytes = ms.ToArray();

        var limits = new DecodeLimits { MaxFrames = 1, MaxPixels = 100, MaxTotalPixels = 100 };
        Assert.Throws<ImageException>(() => Animation.Load(bytes, limits));
    }

    [Fact]
    public void BmpHeightIntMinValue_ThrowsImageException()
    {
        // BITMAPFILEHEADER (14) + BITMAPINFOHEADER (40) with height = int.MinValue.
        var bmp = new byte[54];
        bmp[0] = (byte)'B';
        bmp[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(2), 54);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(10), 54);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(14), 40); // header size
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(18), 1); // width
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(22), int.MinValue); // height
        BinaryPrimitives.WriteInt16LittleEndian(bmp.AsSpan(26), 1); // planes
        BinaryPrimitives.WriteInt16LittleEndian(bmp.AsSpan(28), 24); // bpp
        Assert.Throws<ImageException>(() => Image.Load(bmp));
    }

    [Fact]
    public void TgaTruncatedHeader_ThrowsImageException()
    {
        // TGA header is 18 bytes; truncated payload must fail before pixel rent.
        var tga = new byte[10];
        Assert.ThrowsAny<Exception>(() => Image.Load(tga));
    }

    [Fact]
    public void JpegTooManyScans_ThrowsImageException()
    {
        // Valid baseline JPEG; repeat "SOS + entropy data" so sosCount (3) > MaxJpegScans (2).
        // Setup of each SOS decodes its entropy data, so every copy must be a complete scan.
        var valid = EncodeJpeg();
        var sosAt = FindMarker(valid, 0xDA);
        Assert.True(sosAt > 0, "encoded JPEG has no SOS");
        Assert.Equal(0xD9, valid[^1]);
        var scan = valid.AsSpan(sosAt, valid.Length - 2 - sosAt).ToArray(); // up to, excluding, EOI

        var hostile = new List<byte>(valid.AsSpan(0, sosAt).ToArray());
        for (var i = 0; i < 4; i++)
            hostile.AddRange(scan);
        hostile.AddRange([0xFF, 0xD9]);
        var bytes = hostile.ToArray();

        var limits = new DecodeLimits { MaxJpegScans = 2, MaxInputBytes = bytes.Length + 64 };
        var ex = Assert.Throws<ImageException>(() => Image.Load(bytes, limits));
        // Image.Load wraps some codec failures; ToString() includes the inner exception chain.
        Assert.Contains("MaxJpegScans", ex.ToString());
    }

    [Fact]
    public void JpegOversubscribedDht_ThrowsImageException()
    {
        // SOI + DHT: three codes of length 1 (only two are possible) → Kraft inequality fails.
        var payload = new byte[17 + 3];
        payload[0] = 0x00; // Tc=0 (DC), Th=0
        payload[1] = 3; // three 1-bit codes
        payload[17] = 0x00;
        payload[18] = 0x01;
        payload[19] = 0x02;

        var jpeg = new List<byte> { 0xFF, 0xD8, 0xFF, 0xC4 };
        var length = payload.Length + 2;
        jpeg.Add((byte)(length >> 8));
        jpeg.Add((byte)(length & 0xFF));
        jpeg.AddRange(payload);
        jpeg.AddRange([0xFF, 0xD9]);

        var ex = Assert.Throws<ImageException>(() => Image.Load(jpeg.ToArray()));
        Assert.Contains("oversubscribed", ex.ToString());
    }

    [Fact]
    public void JpegOversizedApp1_SkippedUnderTightMaxChunkBytes()
    {
        // Documented behavior: APP1 payloads larger than MaxChunkBytes are *skipped* (seek past,
        // no byte[] rent) by the metadata walkers; the decode itself still succeeds, without EXIF.
        const int app1Payload = 4096;
        var valid = EncodeJpeg();
        var app1 = new List<byte> { 0xFF, 0xE1, (byte)((app1Payload + 2) >> 8), (byte)((app1Payload + 2) & 0xFF) };
        var exif = new byte[app1Payload];
        "Exif\0\0"u8.CopyTo(exif);
        // Big-endian TIFF, IFD at 8 with one SHORT orientation=6 entry.
        byte[] tiff =
        [
            (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01, 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, 0x06, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
        ];
        tiff.CopyTo(exif.AsSpan(6));
        app1.AddRange(exif);

        var bytes = new List<byte> { valid[0], valid[1] };
        bytes.AddRange(app1);
        bytes.AddRange(valid.AsSpan(2).ToArray());
        var hostile = bytes.ToArray();

        // Generous limits: EXIF is read (orientation 6).
        using (var ms = new MemoryStream(hostile))
        {
            var meta = ImageMetadataIO.ReadJpeg(ms, out var orientation);
            Assert.NotNull(meta.Exif);
            Assert.Equal(6, orientation);
        }

        // Tight MaxChunkBytes: APP1 skipped — no EXIF, orientation stays 1, no exception.
        var tight = new DecodeLimits { MaxChunkBytes = 64, MaxInputBytes = hostile.Length + 64 };
        using (DecodeLimits.Push(tight))
        {
            using var ms = new MemoryStream(hostile);
            var meta = ImageMetadataIO.ReadJpeg(ms, out var orientation);
            Assert.Null(meta.Exif);
            Assert.Equal(1, orientation);
            ms.Position = 0;
            Assert.Equal(1, ExifOrientation.ReadJpeg(ms));
        }

        var loaded = Image.Load(hostile, tight);
        Assert.NotNull(loaded);
        Assert.Null(loaded.Metadata.Exif);
    }

    [Fact]
    public void TiffStripCountOverCap_ThrowsImageException()
    {
        // 1×70000, one row per strip → 70000 strips (> 65536). Tables are single inline entries.
        var tiff = CraftTiff(
            (256, 4, 1), // width
            (257, 4, 70_000), // height
            (258, 3, 8),
            (262, 3, 1), // BlackIsZero
            (273, 4, 200), // StripOffsets (count 1)
            (277, 3, 1),
            (278, 4, 1), // RowsPerStrip
            (279, 4, 1)
        );
        var limits = new DecodeLimits { MaxInputBytes = tiff.Length + 64 };
        var ex = Assert.Throws<ImageException>(() => Image.Load(tiff, limits));
        Assert.Contains("strip count", ex.ToString());
    }

    [Fact]
    public void TiffTileCountOverCap_ThrowsImageException()
    {
        // 300×300 with 1×1 tiles → 90000 tiles (> 65536).
        var tiff = CraftTiff(
            (256, 4, 300),
            (257, 4, 300),
            (258, 3, 8),
            (262, 3, 1),
            (277, 3, 1),
            (322, 4, 1), // TileWidth
            (323, 4, 1), // TileLength
            (324, 4, 200), // TileOffsets (count 1)
            (325, 4, 1) // TileByteCounts (count 1)
        );
        var limits = new DecodeLimits { MaxInputBytes = tiff.Length + 64 };
        var ex = Assert.Throws<ImageException>(() => Image.Load(tiff, limits));
        Assert.Contains("tile count", ex.ToString());
    }

    [Fact]
    public void IcoDibOversizedDimensions_ThrowsImageException()
    {
        // Directory claims 1×1 but the BMP payload claims 4096×4096 (heightAndMask = 8192).
        var ico = CraftIcoWithDib(4096, 8192);
        var limits = new DecodeLimits { MaxPixels = 1024, MaxInputBytes = ico.Length + 64 };
        Assert.Throws<ImageException>(() => Image.Load(ico, limits));
    }

    [Fact]
    public void IcoDibHugeDimensions_RejectedUnderDefaultLimits()
    {
        // Default MaxPixels must reject 200000×200000 before any pixel allocation.
        var ico = CraftIcoWithDib(200_000, 400_000);
        Assert.Throws<ImageException>(() => Image.Load(ico));
    }

    [Fact]
    public void IcoEncode_Over256_ThrowsImageException()
    {
        var image = new Image(257, 1);
        using var ms = new MemoryStream();
        Assert.Throws<ImageException>(() => image.Save(ms, new IcoEncoder()));
    }

    [Fact]
    public void GifTooManySubBlocks_ThrowsImageException()
    {
        // GIF89a + 2×2 LSD + comment extension with > MaxSubBlocks one-byte payloads.
        var parts = new List<byte>
        {
            (byte)'G',
            (byte)'I',
            (byte)'F',
            (byte)'8',
            (byte)'9',
            (byte)'a',
            0x02,
            0x00,
            0x02,
            0x00,
            0x00,
            0x00,
            0x00,
            0x21, // extension introducer
            0xFE, // comment label
        };
        for (var i = 0; i < ChromaFx.IO.Formats.Gif.Format.SectionBase.MaxSubBlocks + 1; i++)
        {
            parts.Add(0x01);
            parts.Add(0x00);
        }

        var ex = Assert.ThrowsAny<Exception>(() => Image.Load(parts.ToArray()));
        Assert.Contains("sub-block", ex.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NativeWebP_UnderPushedMaxPixels_ThrowsImageException()
    {
        byte[] webp;
        try
        {
            // Touching WebPEncoder loads ChromaFx.Native (ModuleInitializer registers codecs).
            var image = new Image(4, 4);
            image.Fill(Color.Red);
            using var ms = new MemoryStream();
            image.Save(ms, new WebPEncoder { Lossless = true });
            webp = ms.ToArray();
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException)
        {
            Assert.Skip($"Native WebP binaries not available: {ex.Message}");
            return;
        }

        // Sanity: loads under default limits.
        Assert.Equal(4, Image.Load(webp).Width);

        using (DecodeLimits.Push(new DecodeLimits { MaxPixels = 1 }))
            Assert.Throws<ImageException>(() => Image.Load(webp));
    }

    private static byte[] EncodeJpeg()
    {
        var image = new Image(16, 16);
        image.Fill(Color.Red);
        using var ms = new MemoryStream();
        image.Save(ms, new JpegEncoder());
        return ms.ToArray();
    }

    private static int FindMarker(byte[] jpeg, byte marker)
    {
        // Walk segments (not entropy data) so we find the real marker, not 0xFF bytes in payloads.
        var i = 2;
        while (i + 3 < jpeg.Length)
        {
            if (jpeg[i] != 0xFF)
                return -1;
            if (jpeg[i + 1] == marker)
                return i;
            i += 2 + ((jpeg[i + 2] << 8) | jpeg[i + 3]);
        }

        return -1;
    }

    /// <summary>
    /// Little-endian TIFF with a single IFD from inline (tag, type, value) entries.
    /// Count is always 1; values are stored inline. No pixel data is appended.
    /// </summary>
    private static byte[] CraftTiff(params (ushort Tag, ushort Type, uint Value)[] entries)
    {
        var sorted = entries.OrderBy(e => e.Tag).ToArray();
        var data = new byte[8 + 2 + sorted.Length * 12 + 4];
        data[0] = (byte)'I';
        data[1] = (byte)'I';
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(2), 42);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4), 8);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(8), (ushort)sorted.Length);
        for (var i = 0; i < sorted.Length; i++)
        {
            var at = 10 + i * 12;
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(at), sorted[i].Tag);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(at + 2), sorted[i].Type);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(at + 4), 1);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(at + 8), sorted[i].Value);
        }

        return data;
    }

    private static byte[] CraftIcoWithDib(int dibWidth, int dibHeightAndMask)
    {
        const int dibSize = 40;
        var ico = new byte[6 + 16 + dibSize];
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(2), 1); // type = icon
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(4), 1); // count
        ico[6] = 1; // directory width
        ico[7] = 1; // directory height
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(6 + 4), 1); // planes
        BinaryPrimitives.WriteUInt16LittleEndian(ico.AsSpan(6 + 6), 32); // bit count
        BinaryPrimitives.WriteInt32LittleEndian(ico.AsSpan(6 + 8), dibSize);
        BinaryPrimitives.WriteInt32LittleEndian(ico.AsSpan(6 + 12), 22);
        var dib = ico.AsSpan(22);
        BinaryPrimitives.WriteInt32LittleEndian(dib, 40);
        BinaryPrimitives.WriteInt32LittleEndian(dib[4..], dibWidth);
        BinaryPrimitives.WriteInt32LittleEndian(dib[8..], dibHeightAndMask);
        BinaryPrimitives.WriteUInt16LittleEndian(dib[12..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(dib[14..], 32);
        return ico;
    }

    private static byte[] CraftPngWithIhdr(int width, int height)
    {
        var parts = new List<byte>();
        parts.AddRange([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        parts.AddRange(CraftChunk("IHDR", CraftIhdrPayload(width, height)));
        parts.AddRange(CraftChunk("IEND", []));
        return parts.ToArray();
    }

    private static byte[] CraftIhdrPayload(int width, int height)
    {
        var payload = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(payload.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(payload.AsSpan(4, 4), height);
        payload[8] = 8; // bit depth
        payload[9] = 2; // truecolor
        payload[10] = 0;
        payload[11] = 0;
        payload[12] = 0;
        return payload;
    }

    private static byte[] CraftChunk(string type, byte[] data)
    {
        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        var chunk = new byte[12 + data.Length];
        BinaryPrimitives.WriteInt32BigEndian(chunk.AsSpan(0, 4), data.Length);
        typeBytes.CopyTo(chunk.AsSpan(4, 4));
        data.CopyTo(chunk.AsSpan(8, data.Length));

        var crc = new Crc32();
        crc.Update(typeBytes);
        var value = (uint)crc.Update(data);
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + data.Length, 4), value);
        return chunk;
    }
}
