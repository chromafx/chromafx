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

using ChromaFx.Core;
using ChromaFx.Core.Exceptions;

namespace ChromaFx.IO;

/// <summary>
/// Bounded stream buffering for untrusted decode input.
/// </summary>
internal static class StreamInput
{
    internal static byte[] ReadAll(Stream stream, string formatName = "Image")
    {
        ArgumentNullException.ThrowIfNull(stream);
        var limits = DecodeLimits.Current;
        if (stream.CanSeek)
        {
            var remaining = stream.Length - stream.Position;
            if (remaining < 0)
                throw new ImageException($"{formatName} stream position is invalid.");
            limits.EnsureInputBytes(remaining, formatName);
            if (remaining > int.MaxValue)
                throw new ImageException($"{formatName} is too large to decode.");
            var buffer = new byte[(int)remaining];
            stream.ReadExactly(buffer);
            return buffer;
        }

        return ReadAllUnseekable(stream, limits.MaxInputBytes, formatName);
    }

    internal static MemoryStream BufferSeekable(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var buffered = new MemoryStream();
        CopyToLimited(stream, buffered, DecodeLimits.Current.MaxInputBytes);
        buffered.Position = 0;
        return buffered;
    }

    private static byte[] ReadAllUnseekable(Stream source, long maxBytes, string formatName)
    {
        var writer = new System.Buffers.ArrayBufferWriter<byte>(81920);
        while (true)
        {
            var span = writer.GetSpan(81920);
            var read = source.Read(span);
            if (read == 0)
                break;
            writer.Advance(read);
            if (writer.WrittenCount > maxBytes)
                throw new ImageException(
                    $"{formatName} size {writer.WrittenCount} exceeds MaxInputBytes {maxBytes}."
                );
        }

        return writer.WrittenSpan.ToArray();
    }

    private static void CopyToLimited(
        Stream source,
        MemoryStream destination,
        long maxBytes,
        string formatName = "Input"
    )
    {
        var rented = System.Buffers.ArrayPool<byte>.Shared.Rent(81920);
        try
        {
            long total = 0;
            while (true)
            {
                var read = source.Read(rented, 0, rented.Length);
                if (read == 0)
                    break;
                total += read;
                if (total > maxBytes)
                    throw new ImageException(
                        $"{formatName} size {total} exceeds MaxInputBytes {maxBytes}."
                    );
                destination.Write(rented, 0, read);
            }
        }
        finally
        {
            System.Buffers.ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
