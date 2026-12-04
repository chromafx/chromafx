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
using System.Runtime.InteropServices;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Core.Exceptions;

namespace ChromaFx.Native.Codecs;

internal static class NativePixels
{
    /// <summary>
    /// Reads remaining stream bytes. Prefers zero-copy when the source is a publicly
    /// visible <see cref="MemoryStream"/> buffer.
    /// </summary>
    internal static ArraySegment<byte> ReadStream(Stream stream)
    {
        var limits = DecodeLimits.Current;
        if (stream is MemoryStream memory && memory.TryGetBuffer(out var segment))
        {
            var remaining = memory.Length - memory.Position;
            if (remaining < 0)
                throw new ImageException("Image stream position is invalid.");
            limits.EnsureInputBytes(remaining);
            if (remaining > int.MaxValue)
                throw new ImageException("Image is too large to decode.");
            var start = segment.Offset + (int)memory.Position;
            memory.Position = memory.Length;
            return new ArraySegment<byte>(segment.Array!, start, (int)remaining);
        }

        if (stream.CanSeek)
        {
            var remaining = stream.Length - stream.Position;
            if (remaining < 0)
                throw new ImageException("Image stream position is invalid.");
            limits.EnsureInputBytes(remaining);
            if (remaining > int.MaxValue)
                throw new ImageException("Image is too large to decode.");
            var buffer = GC.AllocateUninitializedArray<byte>((int)remaining);
            stream.ReadExactly(buffer);
            return new ArraySegment<byte>(buffer);
        }

        var writer = new ArrayBufferWriter<byte>(81920);
        while (true)
        {
            var span = writer.GetSpan(81920);
            var read = stream.Read(span);
            if (read == 0)
                break;
            writer.Advance(read);
            limits.EnsureInputBytes(writer.WrittenCount);
        }

        if (MemoryMarshal.TryGetArray(writer.WrittenMemory, out var written) && written.Array is not null)
            return written;

        // WrittenMemory should almost always be array-backed; copy only as a last resort.
        var copy = GC.AllocateUninitializedArray<byte>(writer.WrittenCount);
        writer.WrittenSpan.CopyTo(copy);
        return new ArraySegment<byte>(copy);
    }

    internal static byte[] RentTight(Image image, out int length)
    {
        ArgumentNullException.ThrowIfNull(image);
        DecodeLimits.Current.EnsureDimensions(image.Width, image.Height);
        try
        {
            length = checked(image.Width * image.Height * 4);
        }
        catch (OverflowException ex)
        {
            throw new ImageException("Image is too large to encode.", ex);
        }

        var buffer = ArrayPool<byte>.Shared.Rent(length);
        var dest = buffer.AsSpan(0, length);
        var rowBytes = image.Width * 4;
        for (var y = 0; y < image.Height; y++)
        {
            MemoryMarshal.AsBytes(image.GetRowSpan(y)).CopyTo(dest[(y * rowBytes)..]);
        }

        return buffer;
    }

    internal static Image ImageFromTight(ReadOnlySpan<byte> rgba, int width, int height)
    {
        try
        {
            DecodeLimits.Current.EnsureDimensions(width, height);
        }
        catch (OverflowException ex)
        {
            throw new ImageException("Decoded image dimensions overflow.", ex);
        }

        int expected;
        try
        {
            expected = checked(width * height * 4);
        }
        catch (OverflowException ex)
        {
            throw new ImageException("Decoded image is too large.", ex);
        }
        if (rgba.Length < expected)
            throw new ImageException("Decoded image is shorter than its dimensions.");

        var image = new Image(width, height);
        var rowBytes = width * 4;
        for (var y = 0; y < height; y++)
        {
            var row = MemoryMarshal.Cast<byte, Color>(rgba.Slice(y * rowBytes, rowBytes));
            row.CopyTo(image.GetRowSpan(y));
        }

        return image;
    }

    /// <summary>
    /// Builds an <see cref="Animation"/> from packed RGBA frames and GIF-centisecond delays.
    /// </summary>
    internal static Animation AnimationFromPacked(
        ReadOnlySpan<byte> rgba,
        ReadOnlySpan<int> delaysCs,
        int width,
        int height,
        int frameCount,
        ushort repeatCount
    )
    {
        DecodeLimits.Current.EnsureAnimationBudget(width, height, frameCount);
        if (delaysCs.Length < frameCount)
            throw new ImageException("Decoded animation is missing frame delays.");

        int frameBytes;
        int expected;
        try
        {
            frameBytes = checked(width * height * 4);
            expected = checked(frameBytes * frameCount);
        }
        catch (OverflowException ex)
        {
            throw new ImageException("Decoded animation is too large.", ex);
        }
        if (rgba.Length < expected)
            throw new ImageException("Decoded animation is shorter than its dimensions.");

        var frames = new Image[frameCount];
        var delays = new short[frameCount];
        for (var i = 0; i < frameCount; i++)
        {
            frames[i] = ImageFromTight(rgba.Slice(i * frameBytes, frameBytes), width, height);
            var delay = delaysCs[i];
            if (delay < short.MinValue)
                delay = short.MinValue;
            else if (delay > short.MaxValue)
                delay = short.MaxValue;
            delays[i] = (short)delay;
        }

        return new Animation(frames, delays) { RepeatCount = repeatCount };
    }

    /// <summary>
    /// Packs animation frames into a contiguous RGBA buffer (ArrayPool). Caller must Return.
    /// </summary>
    internal static byte[] RentAnimationPacked(Animation animation, out int[] delaysCs, out int length)
    {
        ArgumentNullException.ThrowIfNull(animation);
        if (animation.Count == 0)
            throw new ImageException("Animation has no frames.");

        var width = animation[0].Width;
        var height = animation[0].Height;
        DecodeLimits.Current.EnsureAnimationBudget(width, height, animation.Count);
        int frameBytes;
        try
        {
            frameBytes = checked(width * height * 4);
            length = checked(frameBytes * animation.Count);
        }
        catch (OverflowException ex)
        {
            throw new ImageException("Animation is too large to encode.", ex);
        }

        var buffer = ArrayPool<byte>.Shared.Rent(length);
        delaysCs = new int[animation.Count];
        for (var i = 0; i < animation.Count; i++)
        {
            var frame = animation[i];
            if (frame.Width != width || frame.Height != height)
            {
                ArrayPool<byte>.Shared.Return(buffer);
                throw new ImageException("Animation frames must share the same dimensions.");
            }

            var dest = buffer.AsSpan(i * frameBytes, frameBytes);
            var rowBytes = width * 4;
            for (var y = 0; y < height; y++)
                MemoryMarshal.AsBytes(frame.GetRowSpan(y)).CopyTo(dest[(y * rowBytes)..]);
            delaysCs[i] = animation.GetFrameDelayCs(i);
        }

        return buffer;
    }
}
