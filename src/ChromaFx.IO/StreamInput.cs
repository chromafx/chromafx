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

        // Zero-copy when the stream is already a publicly-visible exact buffer (e.g. BufferSeekable).
        if (stream is MemoryStream ms && ms.TryGetBuffer(out var segment))
        {
            var pos = (int)ms.Position;
            var remaining = checked((int)(ms.Length - ms.Position));
            limits.EnsureInputBytes(remaining, formatName);
            if (remaining == 0)
                return [];
            if (pos == 0 && segment.Offset == 0 && remaining == segment.Count && remaining == segment.Array!.Length)
                return segment.Array;
            return segment.AsSpan(pos, remaining).ToArray();
        }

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
        var bytes = ReadAll(stream);
        return new MemoryStream(bytes, 0, bytes.Length, writable: false, publiclyVisible: true);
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
}
