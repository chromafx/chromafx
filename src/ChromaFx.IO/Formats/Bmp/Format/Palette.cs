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

namespace ChromaFx.IO.Formats.Bmp.Format;

/// <summary>
/// Palette used by the bitmap
/// </summary>
internal class Palette
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Palette" /> class.
    /// </summary>
    /// <param name="numberOfColors">The number of colors.</param>
    /// <param name="data">The data.</param>
    public Palette(int numberOfColors, byte[] data)
    {
        NumberOfColors = numberOfColors;
        if (NumberOfColors > 0)
        {
            Data = new byte[NumberOfColors * 4];
            Array.Copy(data, Data, NumberOfColors * 4);
        }
    }

    /// <summary>
    /// Gets the data inside the palette
    /// </summary>
    /// <value>The data inside the palette</value>
    public byte[] Data { get; }

    /// <summary>
    /// Gets or sets the number of colors.
    /// </summary>
    /// <value>The number of colors.</value>
    public int NumberOfColors { get; }

    /// <summary>
    /// Reads the specified palette information
    /// </summary>
    /// <param name="header">The header.</param>
    /// <param name="stream">The stream.</param>
    /// <returns>The resulting palette information</returns>
    public static Palette Read(Header header, Stream stream)
    {
        var numberOfColors =
            header.ColorsUsed == 0 && header.Bpp < 16
                ? (int)Math.Pow(2, header.Bpp)
                : header.ColorsUsed;
        if (numberOfColors < 0 || numberOfColors > 256)
            throw new ImageException($"BMP palette color count {numberOfColors} is invalid.");
        long paletteBytes = (long)numberOfColors * 4;
        DecodeLimits.Current.EnsureChunkBytes(paletteBytes, "BMP palette");
        var data = new byte[paletteBytes];
        if (numberOfColors > 0)
            stream.ReadExactly(data);
        return new Palette(numberOfColors, data);
    }

    /// <summary>
    /// Writes the data to the specified writer.
    /// </summary>
    /// <param name="writer">The writer.</param>
    public static void Write(BinaryWriter writer) { }
}
