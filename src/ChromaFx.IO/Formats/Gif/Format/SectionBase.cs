/*
 * Copyright 2017–2020 JaCraig
 * Modifications Copyright 2023–2026 Ho Tzin Mein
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

namespace ChromaFx.IO.Formats.Gif.Format;

/// <summary>
/// Section base class
/// </summary>
/// <seealso cref="ISection" />
internal abstract class SectionBase : ISection
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SectionBase"/> class.
    /// </summary>
    protected SectionBase() { }

    /// <summary>
    /// Writes to the specified writer.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <returns>True if it writes successfully, false otherwise</returns>
    public abstract bool Write(EndianBinaryWriter writer);

    /// <summary>
    /// Soft ceiling on GIF data sub-blocks per extension/skip (CPU DoS under MaxInputBytes).
    /// </summary>
    internal const int MaxSubBlocks = 65_536;

    /// <summary>
    /// Skips GIF data sub-blocks until a zero-length block (or throws on EOF / over-cap).
    /// </summary>
    internal static void SkipSubBlocks(Stream stream)
    {
        var count = 0;
        var flag = stream.ReadByte();
        while (flag > 0)
        {
            if (++count > MaxSubBlocks)
                throw new ImageException($"GIF sub-block count exceeds {MaxSubBlocks}.");
            stream.Seek(flag, SeekOrigin.Current);
            flag = stream.ReadByte();
        }
        if (flag < 0)
            throw new ImageException("GIF stream ended while skipping sub-blocks.");
    }

    /// <summary>
    /// Skips the specified number of bytes in the stream, then remaining sub-blocks.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="length">The length.</param>
    /// <returns>The stream</returns>
    protected static Stream Skip(Stream stream, int length)
    {
        stream.Seek(length, SeekOrigin.Current);
        SkipSubBlocks(stream);
        return stream;
    }
}
