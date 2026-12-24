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
using System.IO.Compression;
using System.Text;
using ChromaFx.Core;

namespace ChromaFx.IO.Formats;

/// <summary>
/// Extracts and writes EXIF / XMP / ICC blobs for JPEG, PNG, TIFF, and WebP.
/// AVIF/JPEG XL still bags go through native codecs (same Image.Metadata model).
/// </summary>
internal static class ImageMetadataIO
{
    private static readonly byte[] ExifHeader = [0x45, 0x78, 0x69, 0x66, 0x00, 0x00];
    private static readonly byte[] XmpJpegHeader =
        "http://ns.adobe.com/xap/1.0/\0"u8.ToArray();
    private static readonly byte[] IccJpegHeader = "ICC_PROFILE\0"u8.ToArray();
    private const string XmpKeyword = "XML:com.adobe.xmp";
    private const string IccPngName = "ICC profile";

    /// <summary>
    /// Private TIFF IFD tag holding an opaque EXIF mini-TIFF (same <c>II</c>/<c>MM</c> bag as PNG <c>eXIf</c>).
    /// </summary>
    internal const ushort TiffExifBagTag = 65000;

    /// <summary>TIFF XMP packet (Adobe tag 700).</summary>
    internal const ushort TiffXmpTag = 700;

    /// <summary>TIFF InterColorProfile tag 34675 (raw ICC profile bytes).</summary>
    internal const ushort TiffIccTag = 34675;

    /// <summary>
    /// One header walk: capture EXIF/XMP and orientation (tag 274). Restores stream position.
    /// </summary>
    internal static ImageMetadata ReadJpeg(Stream stream, out int orientation)
    {
        var meta = new ImageMetadata();
        orientation = 1;
        List<(byte Seq, byte[] Data)> iccParts = null;
        var iccTotal = 0;
        if (stream is not { CanSeek: true })
            return meta;

        var start = stream.Position;
        try
        {
            Span<byte> marker = stackalloc byte[2];
            if (!TryFill(stream, marker) || marker[0] != 0xFF || marker[1] != 0xD8)
                return meta;

            while (TryReadMarker(stream, out var kind))
            {
                if (kind is 0xD8 or 0xD9 or 0xDA)
                    break;
                if (kind == 0x01 || kind is >= 0xD0 and <= 0xD7)
                    continue;
                if (!TryFill(stream, marker))
                    break;

                var length = (marker[0] << 8) | marker[1];
                if (length < 2)
                    break;
                var payload = length - 2;
                var isApp1 = kind == 0xE1;
                var isApp2 = kind == 0xE2;
                if (
                    (!isApp1 && !isApp2)
                    || payload < 6
                    || payload > DecodeLimits.Current.MaxChunkBytes
                )
                {
                    stream.Seek(payload, SeekOrigin.Current);
                    continue;
                }

                var data = new byte[payload];
                stream.ReadExactly(data);
                if (isApp2 && StartsWith(data, IccJpegHeader) && data.Length >= IccJpegHeader.Length + 2)
                {
                    var seq = data[IccJpegHeader.Length];
                    var total = data[IccJpegHeader.Length + 1];
                    if (seq >= 1 && total >= seq && total <= 255)
                    {
                        if (iccParts is null)
                        {
                            iccParts = [];
                            iccTotal = total;
                        }

                        if (total == iccTotal)
                        {
                            iccParts.Add(
                                (seq, data.AsSpan(IccJpegHeader.Length + 2).ToArray())
                            );
                        }
                    }
                }
                else if (StartsWith(data, ExifHeader))
                {
                    if (meta.Exif is null)
                        meta.Exif = data.AsSpan(6).ToArray();
                    if (orientation == 1)
                    {
                        var o = ExifOrientation.ReadExifBlob(data);
                        if (o != 0)
                            orientation = o;
                    }
                }
                else if (StartsWith(data, XmpJpegHeader) && string.IsNullOrEmpty(meta.Xmp))
                {
                    meta.Xmp = Encoding.UTF8.GetString(
                        data,
                        XmpJpegHeader.Length,
                        data.Length - XmpJpegHeader.Length
                    );
                }
            }

            if (iccParts is { Count: > 0 } && iccParts.Count == iccTotal)
            {
                iccParts.Sort((a, b) => a.Seq.CompareTo(b.Seq));
                var complete = true;
                for (var i = 0; i < iccParts.Count; i++)
                {
                    if (iccParts[i].Seq != i + 1)
                    {
                        complete = false;
                        break;
                    }
                }

                if (complete)
                {
                    var totalBytes = 0;
                    foreach (var part in iccParts)
                        totalBytes += part.Data.Length;
                    var profile = new byte[totalBytes];
                    var at = 0;
                    foreach (var part in iccParts)
                    {
                        part.Data.CopyTo(profile.AsSpan(at));
                        at += part.Data.Length;
                    }

                    meta.IccProfile = profile;
                }
            }

            return meta;
        }
        catch (EndOfStreamException)
        {
            return meta;
        }
        finally
        {
            stream.Position = start;
        }
    }

    /// <summary>
    /// One PNG walk: capture eXIf/iTXt XMP and orientation. Restores stream position.
    /// </summary>
    internal static ImageMetadata ReadPng(Stream stream, out int orientation)
    {
        var meta = new ImageMetadata();
        orientation = 1;
        if (stream is not { CanSeek: true })
            return meta;

        var start = stream.Position;
        try
        {
            Span<byte> signature = stackalloc byte[8];
            if (
                !TryFill(stream, signature)
                || signature[0] != 0x89
                || signature[1] != 0x50
                || signature[2] != 0x4E
                || signature[3] != 0x47
            )
                return meta;

            Span<byte> header = stackalloc byte[8];
            while (TryFill(stream, header))
            {
                var length = BinaryPrimitives.ReadInt32BigEndian(header);
                if (length < 0 || length > DecodeLimits.Current.MaxChunkBytes)
                    break;
                var type0 = header[4];
                var type1 = header[5];
                var type2 = header[6];
                var type3 = header[7];
                var end = type0 == (byte)'I' && type1 == (byte)'E' && type2 == (byte)'N' && type3 == (byte)'D';
                if (end)
                    break;

                var isExif =
                    type0 == (byte)'e'
                    && type1 == (byte)'X'
                    && type2 == (byte)'I'
                    && type3 == (byte)'f';
                var isItxt =
                    type0 == (byte)'i'
                    && type1 == (byte)'T'
                    && type2 == (byte)'X'
                    && type3 == (byte)'t';
                var isIcc =
                    type0 == (byte)'i'
                    && type1 == (byte)'C'
                    && type2 == (byte)'C'
                    && type3 == (byte)'P';

                // Skip IDAT and other payload chunks without allocating (CRC is 4 bytes after data).
                // Also skip duplicate eXIf/iTXt/iCCP once we already captured metadata.
                if (
                    (!isExif && !isItxt && !isIcc)
                    || (isExif && meta.Exif is not null)
                    || (isItxt && !string.IsNullOrEmpty(meta.Xmp))
                    || (isIcc && meta.IccProfile is not null)
                )
                {
                    stream.Seek((long)length + 4, SeekOrigin.Current);
                    continue;
                }

                if (length > DecodeLimits.Current.MaxChunkBytes)
                {
                    stream.Seek((long)length + 4, SeekOrigin.Current);
                    continue;
                }

                var data = new byte[length];
                if (length > 0)
                    stream.ReadExactly(data);
                stream.Seek(4, SeekOrigin.Current);

                if (isExif && length >= 8)
                {
                    if (meta.Exif is null)
                        meta.Exif = data;
                    if (orientation == 1)
                    {
                        var o = ExifOrientation.ReadExifBlob(data);
                        if (o != 0)
                            orientation = o;
                    }
                }
                else if (
                    isItxt
                    && string.IsNullOrEmpty(meta.Xmp)
                    && TryParseItxtXmp(data, out var xmp)
                )
                {
                    meta.Xmp = xmp;
                }
                else if (isIcc && TryParseIccPng(data, out var profile))
                {
                    meta.IccProfile = profile;
                }
            }

            return meta;
        }
        catch (EndOfStreamException)
        {
            return meta;
        }
        finally
        {
            stream.Position = start;
        }
    }

    /// <summary>
    /// Attaches decoded metadata and normalizes pixels to the sRGB working space
    /// (matrix/TRC ICC profiles are converted and then cleared; all other profiles are
    /// preserved untouched). Called by every still-image decode path that carries metadata.
    /// </summary>
    internal static void Attach(Image image, ImageMetadata meta)
    {
        if (image is null || meta is null || meta.IsEmpty)
            return;
        image.SetMetadata(meta);
        IccSrgbConversion.ConvertToSrgb(image);
    }

    /// <summary>
    /// Clone EXIF bag with orientation tag 274 forced to 1 (pixels already upright).
    /// </summary>
    internal static byte[] ExifWithOrientationOne(byte[] exif) =>
        WithOrientationOne((byte[])exif.Clone());

    /// <summary>
    /// True when <paramref name="blob"/> looks like a TIFF EXIF payload (<c>II</c>/<c>MM</c> + magic 42).
    /// </summary>
    internal static bool LooksLikeExifBag(ReadOnlySpan<byte> blob)
    {
        if (blob.Length < 8)
            return false;
        if (!(blob[0] == (byte)'I' && blob[1] == (byte)'I') && !(blob[0] == (byte)'M' && blob[1] == (byte)'M'))
            return false;
        var little = blob[0] == (byte)'I';
        return ReadU16(blob, 2, little) == 42;
    }

    /// <summary>
    /// One RIFF walk: capture EXIF/XMP chunks and orientation (tag 274).
    /// </summary>
    internal static ImageMetadata ReadWebP(ReadOnlySpan<byte> data, out int orientation)
    {
        var meta = new ImageMetadata();
        orientation = 1;
        if (data.Length < 12 || data[0] != (byte)'R' || data[8] != (byte)'W' || data[11] != (byte)'P')
            return meta;

        var offset = 12;
        while (offset + 8 <= data.Length)
        {
            var size = BinaryPrimitives.ReadInt32LittleEndian(data[(offset + 4)..]);
            if (size < 0 || offset + 8L + size > data.Length)
                break;

            var type0 = data[offset];
            var type1 = data[offset + 1];
            var type2 = data[offset + 2];
            var type3 = data[offset + 3];
            var payload = data.Slice(offset + 8, size);

            if (size > DecodeLimits.Current.MaxChunkBytes)
            {
                offset += 8 + size + (size & 1);
                continue;
            }

            if (type0 == (byte)'E' && type1 == (byte)'X' && type2 == (byte)'I' && type3 == (byte)'F')
            {
                if (meta.Exif is null)
                    meta.Exif = StripExifPrefix(payload);
                if (orientation == 1)
                {
                    var o = ExifOrientation.ReadExifBlob(payload);
                    if (o != 0)
                        orientation = o;
                }
            }
            else if (
                type0 == (byte)'I'
                && type1 == (byte)'C'
                && type2 == (byte)'C'
                && type3 == (byte)'P'
                && meta.IccProfile is null
                && size > 0
            )
            {
                meta.IccProfile = payload.ToArray();
            }
            else if (
                type0 == (byte)'X'
                && type1 == (byte)'M'
                && type2 == (byte)'P'
                && type3 == (byte)' '
                && string.IsNullOrEmpty(meta.Xmp)
                && size > 0
            )
            {
                meta.Xmp = Encoding.UTF8.GetString(payload);
            }

            offset += 8 + size + (size & 1);
        }

        return meta;
    }

    private static byte[] StripExifPrefix(ReadOnlySpan<byte> data)
    {
        if (
            data.Length >= 6
            && data[0] == (byte)'E'
            && data[1] == (byte)'x'
            && data[2] == (byte)'i'
            && data[3] == (byte)'f'
            && data[4] == 0
            && data[5] == 0
        )
            data = data[6..];
        return data.ToArray();
    }

    internal static void WriteJpeg(BinaryWriter writer, ImageMetadata meta)
    {
        if (meta is null || meta.IsEmpty)
            return;

        if (meta.Exif is { Length: > 0 })
        {
            var tiff = WithOrientationOne((byte[])meta.Exif.Clone());
            var payloadLen = 6 + tiff.Length;
            // APP1 length is uint16 including the 2 length bytes (max payload 65533).
            if (payloadLen + 2 <= 0xFFFF)
            {
                writer.Write((byte)0xFF);
                writer.Write((byte)0xE1);
                writer.Write((byte)((payloadLen + 2) >> 8));
                writer.Write((byte)((payloadLen + 2) & 0xFF));
                writer.Write(ExifHeader);
                writer.Write(tiff);
            }
        }

        if (!string.IsNullOrEmpty(meta.Xmp))
        {
            var xmpBytes = Encoding.UTF8.GetBytes(meta.Xmp);
            var payloadLen = XmpJpegHeader.Length + xmpBytes.Length;
            if (payloadLen + 2 <= 0xFFFF)
            {
                writer.Write((byte)0xFF);
                writer.Write((byte)0xE1);
                writer.Write((byte)((payloadLen + 2) >> 8));
                writer.Write((byte)((payloadLen + 2) & 0xFF));
                writer.Write(XmpJpegHeader);
                writer.Write(xmpBytes);
            }
        }

        if (meta.IccProfile is { Length: > 0 } icc)
        {
            // APP2 segments are uint16-length-prefixed; sequence numbers cap the profile
            // at 255 chunks. Header per chunk: "ICC_PROFILE\0" + seq + total.
            const int chunkData = 0xFFFF - 2 - 14;
            var total = (icc.Length + chunkData - 1) / chunkData;
            if (total <= 255)
            {
                for (var i = 0; i < total; i++)
                {
                    var offset = i * chunkData;
                    var count = Math.Min(chunkData, icc.Length - offset);
                    var payloadLen = 14 + count;
                    writer.Write((byte)0xFF);
                    writer.Write((byte)0xE2);
                    writer.Write((byte)((payloadLen + 2) >> 8));
                    writer.Write((byte)((payloadLen + 2) & 0xFF));
                    writer.Write(IccJpegHeader);
                    writer.Write((byte)(i + 1));
                    writer.Write((byte)total);
                    writer.Write(icc.AsSpan(offset, count));
                }
            }
        }
    }

    internal static void WritePngAncillary(BinaryWriter writer, ImageMetadata meta)
    {
        if (meta is null || meta.IsEmpty)
            return;

        if (meta.IccProfile is { Length: > 0 } icc)
        {
            var name = Encoding.ASCII.GetBytes(IccPngName);
            var compressed = CompressIcc(icc);
            var data = new byte[name.Length + 2 + compressed.Length];
            name.CopyTo(data, 0);
            data[name.Length] = 0; // null terminator
            data[name.Length + 1] = 0; // compression method: deflate/zlib
            compressed.CopyTo(data.AsSpan(name.Length + 2));
            WritePngChunk(writer, "iCCP", data);
        }

        if (meta.Exif is { Length: > 0 })
        {
            var tiff = WithOrientationOne((byte[])meta.Exif.Clone());
            WritePngChunk(writer, "eXIf", tiff);
        }

        if (!string.IsNullOrEmpty(meta.Xmp))
        {
            var keyword = Encoding.ASCII.GetBytes(XmpKeyword);
            var text = Encoding.UTF8.GetBytes(meta.Xmp);
            var data = new byte[keyword.Length + 5 + text.Length];
            keyword.CopyTo(data, 0);
            var i = keyword.Length;
            data[i++] = 0; // null
            data[i++] = 0; // compression flag
            data[i++] = 0; // compression method
            data[i++] = 0; // language tag null
            data[i++] = 0; // translated keyword null
            text.CopyTo(data.AsSpan(i));
            WritePngChunk(writer, "iTXt", data);
        }
    }

    private static void WritePngChunk(BinaryWriter writer, string type, byte[] data)
    {
        Span<byte> len = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(len, data.Length);
        writer.Write(len);
        var typeBytes = Encoding.ASCII.GetBytes(type);
        writer.Write(typeBytes);
        writer.Write(data);
        var crc = new Png.Format.Helpers.Crc32();
        crc.Update(typeBytes);
        var value = (uint)crc.Update(data);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, value);
        writer.Write(crcBytes);
    }

    private static byte[] WithOrientationOne(byte[] tiff)
    {
        if (tiff.Length < 8)
            return tiff;
        if (!(tiff[0] == (byte)'I' && tiff[1] == (byte)'I') && !(tiff[0] == (byte)'M' && tiff[1] == (byte)'M'))
            return tiff;

        var little = tiff[0] == (byte)'I';
        if (ReadU16(tiff, 2, little) != 42)
            return tiff;
        var ifd = (int)ReadU32(tiff, 4, little);
        if ((uint)ifd + 2 > (uint)tiff.Length)
            return tiff;
        var count = ReadU16(tiff, ifd, little);
        for (var i = 0; i < count; i++)
        {
            var entry = ifd + 2 + i * 12;
            if ((uint)entry + 12 > (uint)tiff.Length)
                break;
            if (ReadU16(tiff, entry, little) != 274)
                continue;

            var type = ReadU16(tiff, entry + 2, little);
            if (type == 3)
                WriteU16(tiff, entry + 8, little, 1);
            else if (type == 4)
                WriteU32(tiff, entry + 8, little, 1);
            break;
        }

        return tiff;
    }

    private static bool TryParseIccPng(ReadOnlySpan<byte> data, out byte[] profile)
    {
        profile = null;
        // Layout: profile name (null-terminated), compression method byte (0 = zlib), stream.
        var nameEnd = data.IndexOf((byte)0);
        if (nameEnd < 0 || nameEnd + 1 >= data.Length || data[nameEnd + 1] != 0)
            return false;
        profile = TryInflate(data[(nameEnd + 2)..]);
        return profile is { Length: > 0 };
    }

    private static byte[] TryInflate(ReadOnlySpan<byte> data)
    {
        try
        {
            using var input = new MemoryStream(data.ToArray());
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[8192];
            int read;
            long total = 0;
            while ((read = zlib.Read(buffer)) > 0)
            {
                total += read;
                if (total > DecodeLimits.Current.MaxChunkBytes)
                    return null;
                output.Write(buffer, 0, read);
            }

            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static byte[] CompressIcc(byte[] profile)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, leaveOpen: true))
            zlib.Write(profile);
        return output.ToArray();
    }

    private static bool TryParseItxtXmp(ReadOnlySpan<byte> data, out string xmp)
    {
        xmp = null;
        var keywordBytes = Encoding.ASCII.GetBytes(XmpKeyword);
        if (data.Length < keywordBytes.Length + 5)
            return false;
        if (!data[..keywordBytes.Length].SequenceEqual(keywordBytes) || data[keywordBytes.Length] != 0)
            return false;

        var i = keywordBytes.Length + 1;
        var compression = data[i++];
        i++; // method
        // language tag
        while (i < data.Length && data[i] != 0)
            i++;
        if (i >= data.Length)
            return false;
        i++;
        // translated keyword
        while (i < data.Length && data[i] != 0)
            i++;
        if (i >= data.Length)
            return false;
        i++;
        if (compression != 0)
            return false;

        xmp = Encoding.UTF8.GetString(data[i..]);
        return true;
    }

    private static bool StartsWith(ReadOnlySpan<byte> data, ReadOnlySpan<byte> prefix) =>
        data.Length >= prefix.Length && data[..prefix.Length].SequenceEqual(prefix);

    private static bool TryReadMarker(Stream stream, out int marker)
    {
        marker = 0;
        int value;
        do
        {
            value = stream.ReadByte();
            if (value < 0)
                return false;
        } while (value != 0xFF);

        do
        {
            value = stream.ReadByte();
            if (value < 0)
                return false;
        } while (value == 0xFF);

        marker = value;
        return true;
    }

    private static bool TryFill(Stream stream, Span<byte> buffer)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            var n = stream.Read(buffer[read..]);
            if (n == 0)
                return false;
            read += n;
        }

        return true;
    }

    private static int ReadU16(ReadOnlySpan<byte> data, int offset, bool little) =>
        little
            ? BinaryPrimitives.ReadUInt16LittleEndian(data[offset..])
            : BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    private static uint ReadU32(ReadOnlySpan<byte> data, int offset, bool little) =>
        little
            ? BinaryPrimitives.ReadUInt32LittleEndian(data[offset..])
            : BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    private static void WriteU16(Span<byte> data, int offset, bool little, ushort value)
    {
        if (little)
            BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
        else
            BinaryPrimitives.WriteUInt16BigEndian(data[offset..], value);
    }

    private static void WriteU32(Span<byte> data, int offset, bool little, uint value)
    {
        if (little)
            BinaryPrimitives.WriteUInt32LittleEndian(data[offset..], value);
        else
            BinaryPrimitives.WriteUInt32BigEndian(data[offset..], value);
    }
}
