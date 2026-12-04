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

using System.Buffers;
using System.Text;
using ChromaFx.Core;
using ChromaFx.Core.Exceptions;
using ChromaFx.IO.Formats;

namespace ChromaFx.Native.Codecs;

internal static class JxlCodec
{
    internal static Image Decode(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        NativeLibraryLoader.EnsureRegistered();
        NativeLimits.Current(out var maxPixels, out var maxTotalPixels, out var maxFrames);
        var bytes = NativePixels.ReadStream(stream);
        if (bytes.Count == 0)
            throw new ImageException("JPEG XL data is empty.");

        unsafe
        {
            fixed (byte* data = bytes.AsSpan())
            {
                int infoW;
                int infoH;
                int infoFrames;
                var infoStatus = JxlLib.Info(
                    data,
                    (nuint)bytes.Count,
                    &infoW,
                    &infoH,
                    &infoFrames,
                    maxPixels,
                    maxTotalPixels,
                    maxFrames
                );
                NativeProbe.EnsureStill("JPEG XL", infoW, infoH, infoStatus);

                byte* pixels = null;
                byte* exifPtr = null;
                byte* xmpPtr = null;
                nuint exifSize = 0;
                nuint xmpSize = 0;
                int width;
                int height;
                var status = JxlLib.Decode(
                    data,
                    (nuint)bytes.Count,
                    &pixels,
                    &width,
                    &height,
                    &exifPtr,
                    &exifSize,
                    &xmpPtr,
                    &xmpSize,
                    maxPixels,
                    maxTotalPixels,
                    maxFrames
                );
                if (status != JxlLib.Ok || pixels == null || width <= 0 || height <= 0)
                    throw new ImageException("JPEG XL decode failed.");
                if (width != infoW || height != infoH)
                    throw new ImageException("JPEG XL decode size does not match header probe.");

                try
                {
                    // libjxl applies EXIF orientation to pixels; attach bags only.
                    int length;
                    try
                    {
                        length = checked(width * height * 4);
                    }
                    catch (OverflowException ex)
                    {
                        throw new ImageException("JPEG XL image is too large.", ex);
                    }
                    var image = NativePixels.ImageFromTight(
                        new ReadOnlySpan<byte>(pixels, length),
                        width,
                        height
                    );
                    ImageMetadataIO.Attach(image, MetaFromNative(exifPtr, exifSize, xmpPtr, xmpSize));
                    return image;
                }
                finally
                {
                    JxlLib.Free(pixels);
                    if (exifPtr != null)
                        JxlLib.Free(exifPtr);
                    if (xmpPtr != null)
                        JxlLib.Free(xmpPtr);
                }
            }
        }
    }

    internal static Animation DecodeAnimation(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        NativeLibraryLoader.EnsureRegistered();
        NativeLimits.Current(out var maxPixels, out var maxTotalPixels, out var maxFrames);
        var bytes = NativePixels.ReadStream(stream);
        if (bytes.Count == 0)
            throw new ImageException("JPEG XL data is empty.");

        unsafe
        {
            fixed (byte* data = bytes.AsSpan())
            {
                int infoW;
                int infoH;
                int infoFrames;
                var infoStatus = JxlLib.Info(
                    data,
                    (nuint)bytes.Count,
                    &infoW,
                    &infoH,
                    &infoFrames,
                    maxPixels,
                    maxTotalPixels,
                    maxFrames
                );
                NativeProbe.EnsureAnimation("JPEG XL", infoW, infoH, infoFrames, infoStatus);

                byte* pixels = null;
                int* delays = null;
                int width;
                int height;
                int frameCount;
                int repeatCount;
                var status = JxlLib.DecodeAnim(
                    data,
                    (nuint)bytes.Count,
                    &pixels,
                    &delays,
                    &width,
                    &height,
                    &frameCount,
                    &repeatCount,
                    maxPixels,
                    maxTotalPixels,
                    maxFrames
                );
                if (
                    status != JxlLib.Ok
                    || pixels == null
                    || delays == null
                    || width <= 0
                    || height <= 0
                    || frameCount <= 0
                )
                    throw new ImageException("JPEG XL animation decode failed.");
                if (width != infoW || height != infoH)
                    throw new ImageException("JPEG XL animation size does not match header probe.");

                try
                {
                    int frameBytes;
                    int total;
                    try
                    {
                        frameBytes = checked(width * height * 4);
                        total = checked(frameBytes * frameCount);
                    }
                    catch (OverflowException ex)
                    {
                        throw new ImageException("JPEG XL animation is too large.", ex);
                    }
                    return NativePixels.AnimationFromPacked(
                        new ReadOnlySpan<byte>(pixels, total),
                        new ReadOnlySpan<int>(delays, frameCount),
                        width,
                        height,
                        frameCount,
                        (ushort)Math.Clamp(repeatCount, 0, ushort.MaxValue)
                    );
                }
                finally
                {
                    JxlLib.Free(pixels);
                    JxlLib.Free(delays);
                }
            }
        }
    }

    internal static void Encode(BinaryWriter writer, Image image, int quality, bool lossless)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(image);
        NativeLibraryLoader.EnsureRegistered();
        NativeLimits.Current(out var maxPixels, out var maxTotalPixels, out var maxFrames);
        quality = Math.Clamp(quality, 0, 100);
        var rented = NativePixels.RentTight(image, out _);
        byte[]? exif = image.Metadata?.Exif is { Length: > 0 }
            ? ImageMetadataIO.ExifWithOrientationOne(image.Metadata.Exif)
            : null;
        byte[]? xmp = !string.IsNullOrEmpty(image.Metadata?.Xmp)
            ? Encoding.UTF8.GetBytes(image.Metadata.Xmp)
            : null;
        try
        {
            unsafe
            {
                fixed (byte* rgba = rented)
                fixed (byte* exifPtr = exif)
                fixed (byte* xmpPtr = xmp)
                {
                    byte* output = null;
                    nuint size = 0;
                    var status = JxlLib.Encode(
                        rgba,
                        image.Width,
                        image.Height,
                        image.Width * 4,
                        quality,
                        lossless ? 1 : 0,
                        exifPtr,
                        exif is null ? 0u : (nuint)exif.Length,
                        xmpPtr,
                        xmp is null ? 0u : (nuint)xmp.Length,
                        &output,
                        &size,
                        maxPixels,
                        maxTotalPixels,
                        maxFrames
                    );
                    if (status != JxlLib.Ok || output == null || size == 0)
                        throw new ImageException("JPEG XL encode failed.");

                    try
                    {
                        writer.Write(new ReadOnlySpan<byte>(output, checked((int)size)));
                    }
                    finally
                    {
                        JxlLib.Free(output);
                    }
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    internal static void Encode(BinaryWriter writer, Animation animation, int quality, bool lossless)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(animation);
        if (animation.Count == 0)
            throw new ImageException("Animation has no frames.");
        if (animation.Count == 1)
        {
            Encode(writer, animation[0], quality, lossless);
            return;
        }

        NativeLibraryLoader.EnsureRegistered();
        NativeLimits.Current(out var maxPixels, out var maxTotalPixels, out var maxFrames);
        quality = Math.Clamp(quality, 0, 100);
        var rented = NativePixels.RentAnimationPacked(animation, out var delaysCs, out _);
        try
        {
            unsafe
            {
                fixed (byte* rgba = rented)
                fixed (int* delays = delaysCs)
                {
                    byte* output = null;
                    nuint size = 0;
                    var status = JxlLib.EncodeAnim(
                        rgba,
                        delays,
                        animation[0].Width,
                        animation[0].Height,
                        animation.Count,
                        animation.RepeatCount,
                        quality,
                        lossless ? 1 : 0,
                        &output,
                        &size,
                        maxPixels,
                        maxTotalPixels,
                        maxFrames
                    );
                    if (status != JxlLib.Ok || output == null || size == 0)
                        throw new ImageException("JPEG XL animation encode failed.");

                    try
                    {
                        writer.Write(new ReadOnlySpan<byte>(output, checked((int)size)));
                    }
                    finally
                    {
                        JxlLib.Free(output);
                    }
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private static unsafe ImageMetadata MetaFromNative(
        byte* exifPtr,
        nuint exifSize,
        byte* xmpPtr,
        nuint xmpSize
    )
    {
        var meta = new ImageMetadata();
        var maxChunk = DecodeLimits.Current.MaxChunkBytes;
        if (exifPtr != null && exifSize > 0 && exifSize <= (nuint)maxChunk)
            meta.Exif = new ReadOnlySpan<byte>(exifPtr, checked((int)exifSize)).ToArray();
        if (xmpPtr != null && xmpSize > 0 && xmpSize <= (nuint)maxChunk)
            meta.Xmp = Encoding.UTF8.GetString(new ReadOnlySpan<byte>(xmpPtr, checked((int)xmpSize)));
        return meta;
    }
}
