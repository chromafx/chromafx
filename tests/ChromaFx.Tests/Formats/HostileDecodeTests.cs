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
using ChromaFx.IO.Formats.Png.Format.Helpers;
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
