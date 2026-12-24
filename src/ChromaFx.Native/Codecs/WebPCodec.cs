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

internal static class WebPCodec
{
    internal static Image Decode(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        NativeLibraryLoader.EnsureRegistered();
        NativeLimits.Current(out var maxPixels, out var maxTotalPixels, out var maxFrames);
        var bytes = NativePixels.ReadStream(stream);
        if (bytes.Count == 0)
            throw new ImageException("WebP data is empty.");
        var metadata = ImageMetadataIO.ReadWebP(bytes.AsSpan(), out var orientation);

        unsafe
        {
            fixed (byte* data = bytes.AsSpan())
            {
                int infoW;
                int infoH;
                int infoFrames;
                var infoStatus = WebPLib.Info(
                    data,
                    (nuint)bytes.Count,
                    &infoW,
                    &infoH,
                    &infoFrames
                );
                NativeProbe.EnsureStill("WebP", infoW, infoH, infoStatus);

                byte* pixels = null;
                int width;
                int height;
                var status = WebPLib.Decode(
                    data,
                    (nuint)bytes.Count,
                    &pixels,
                    &width,
                    &height,
                    maxPixels,
                    maxTotalPixels,
                    maxFrames
                );
                if (status != WebPLib.Ok || pixels == null || width <= 0 || height <= 0)
                    throw new ImageException("WebP decode failed.");

                try
                {
                    int length;
                    try
                    {
                        length = checked(width * height * 4);
                    }
                    catch (OverflowException ex)
                    {
                        throw new ImageException("WebP image is too large.", ex);
                    }
                    var image = ExifOrientation.Apply(
                        NativePixels.ImageFromTight(
                            new ReadOnlySpan<byte>(pixels, length),
                            width,
                            height
                        ),
                        orientation
                    );
                    ImageMetadataIO.Attach(image, metadata);
                    return image;
                }
                finally
                {
                    WebPLib.Free(pixels);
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
            throw new ImageException("WebP data is empty.");

        unsafe
        {
            fixed (byte* data = bytes.AsSpan())
            {
                int infoW;
                int infoH;
                int infoFrames;
                var infoStatus = WebPLib.Info(
                    data,
                    (nuint)bytes.Count,
                    &infoW,
                    &infoH,
                    &infoFrames
                );
                NativeProbe.EnsureAnimation("WebP", infoW, infoH, infoFrames, infoStatus);

                byte* pixels = null;
                int* delays = null;
                int width;
                int height;
                int frameCount;
                int repeatCount;
                var status = WebPLib.DecodeAnim(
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
                    status != WebPLib.Ok
                    || pixels == null
                    || delays == null
                    || width <= 0
                    || height <= 0
                    || frameCount <= 0
                )
                    throw new ImageException("WebP animation decode failed.");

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
                        throw new ImageException("WebP animation is too large.", ex);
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
                    WebPLib.Free(pixels);
                    WebPLib.Free(delays);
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
        try
        {
            unsafe
            {
                fixed (byte* rgba = rented)
                {
                    byte* output = null;
                    nuint size = 0;
                    var status = WebPLib.Encode(
                        rgba,
                        image.Width,
                        image.Height,
                        image.Width * 4,
                        quality,
                        lossless ? 1 : 0,
                        &output,
                        &size,
                        maxPixels,
                        maxTotalPixels,
                        maxFrames
                    );
                    if (status != WebPLib.Ok || output == null || size == 0)
                        throw new ImageException("WebP encode failed.");

                    try
                    {
                        WriteStillWithMetadata(writer, image.Metadata, output, size);
                    }
                    finally
                    {
                        WebPLib.Free(output);
                    }
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private static unsafe void WriteStillWithMetadata(
        BinaryWriter writer,
        ImageMetadata meta,
        byte* encoded,
        nuint encodedSize
    )
    {
        if (meta is null || meta.IsEmpty)
        {
            writer.Write(new ReadOnlySpan<byte>(encoded, checked((int)encodedSize)));
            return;
        }

        byte[]? exif = meta.Exif is { Length: > 0 }
            ? ImageMetadataIO.ExifWithOrientationOne(meta.Exif)
            : null;
        byte[]? xmp = !string.IsNullOrEmpty(meta.Xmp) ? Encoding.UTF8.GetBytes(meta.Xmp) : null;
        byte[]? icc = meta.IccProfile is { Length: > 0 } ? meta.IccProfile : null;
        if (exif is null && xmp is null && icc is null)
        {
            writer.Write(new ReadOnlySpan<byte>(encoded, checked((int)encodedSize)));
            return;
        }

        byte* muxed = null;
        nuint muxedSize = 0;
        fixed (byte* exifPtr = exif)
        fixed (byte* xmpPtr = xmp)
        fixed (byte* iccPtr = icc)
        {
            var status = WebPLib.MuxMetadata(
                encoded,
                encodedSize,
                exifPtr,
                exif is null ? 0u : (nuint)exif.Length,
                xmpPtr,
                xmp is null ? 0u : (nuint)xmp.Length,
                iccPtr,
                icc is null ? 0u : (nuint)icc.Length,
                &muxed,
                &muxedSize
            );
            if (status != WebPLib.Ok || muxed == null || muxedSize == 0)
                throw new ImageException("WebP metadata mux failed.");
        }

        try
        {
            writer.Write(new ReadOnlySpan<byte>(muxed, checked((int)muxedSize)));
        }
        finally
        {
            WebPLib.Free(muxed);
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
                    var status = WebPLib.EncodeAnim(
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
                    if (status != WebPLib.Ok || output == null || size == 0)
                        throw new ImageException("WebP animation encode failed.");

                    try
                    {
                        writer.Write(new ReadOnlySpan<byte>(output, checked((int)size)));
                    }
                    finally
                    {
                        WebPLib.Free(output);
                    }
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
