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

#nullable enable

using ChromaFx.Core;
using ChromaFx.Core.Exceptions;
using ChromaFx.IO.Formats.Bmp.Format.PixelFormats;

namespace ChromaFx.IO.Formats.Bmp.Format;

/// <summary>
/// BMP body
/// </summary>
internal class Body
{
    /// <summary>
    /// Initializes a body that owns decoded pixels (decode path).
    /// </summary>
    public Body(Image image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Decoded = image;
        Data = [];
    }

    /// <summary>
    /// Initializes a body from encoded BMP pixel bytes (encode path).
    /// </summary>
    public Body(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        Data = data;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Body" /> class.
    /// </summary>
    public Body(Image image, Header header)
        : this(EncodeImage(image, header)) { }

    private static byte[] EncodeImage(Image image, Header header) =>
        new Rgb24Bit().Encode(header, image);

    /// <summary>
    /// Encoded BMP pixel bytes (write path). Empty when <see cref="Decoded"/> is set.
    /// </summary>
    public byte[] Data { get; set; }

    /// <summary>
    /// Decoded image owned by this body (read path).
    /// </summary>
    public Image? Decoded { get; }

    private static readonly Dictionary<int, IPixelFormat> PixelFormats = new()
    {
        [32] = new Rgb32Bit(),
        [24] = new Rgb24Bit(),
        [16] = new Rgb16Bit(),
        [8] = new Rgb8Bit(),
        [4] = new Rgb4Bit(),
        [1] = new Rgb1Bit(),
    };

    /// <summary>
    /// Reads the specified stream.
    /// </summary>
    public static Body Read(Header header, Palette palette, Stream stream)
    {
        if (!PixelFormats.TryGetValue(header.Bpp, out var format))
            throw new ImageException($"BMP bit depth {header.Bpp} is not supported.");
        try
        {
            var data = format.Read(header, stream);
            var image = new Image(header.Width, header.Height);
            format.DecodeInto(header, data, palette, image);
            return new Body(image);
        }
        catch (AggregateException ex)
        {
            throw new ImageException("BMP pixel decode failed.", ex.Flatten().InnerException ?? ex);
        }
    }

    /// <summary>
    /// Writes to the specified writer.
    /// </summary>
    public void Write(BinaryWriter writer)
    {
        var amount = Data.Length * 3 % 4;
        if (amount != 0)
        {
            amount = 4 - amount;
        }
        writer.Write(Data, 0, Data.Length);
        for (var x = 0; x < amount; ++x)
        {
            writer.Write((byte)0);
        }
    }
}
