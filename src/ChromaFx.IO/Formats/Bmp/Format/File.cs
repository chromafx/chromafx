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

namespace ChromaFx.IO.Formats.Bmp.Format;

/// <summary>
/// BMP file
/// </summary>
/// <seealso cref="IFile"/>
internal class File : FileBase
{
    /// <summary>
    /// Gets or sets the body.
    /// </summary>
    /// <value>The body.</value>
    public Body Body { get; set; }

    /// <summary>
    /// Gets or sets the header.
    /// </summary>
    /// <value>The header.</value>
    public FileHeader FileHeader { get; set; }

    /// <summary>
    /// Gets or sets the header.
    /// </summary>
    /// <value>The header.</value>
    public Header Header { get; set; }

    /// <summary>
    /// Gets or sets the palette.
    /// </summary>
    /// <value>The palette.</value>
    public Palette Palette { get; set; }

    /// <summary>
    /// Decodes the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>This.</returns>
    public override FileBase Decode(Stream stream)
    {
        FileHeader = FileHeader.Read(stream);
        Header = Header.Read(stream);
        // Header.Height is already absolute; TopDown is tracked separately.
        DecodeLimits.Current.EnsureDimensions(Header.Width, Header.Height, "BMP");
        Palette = Palette.Read(Header, stream);
        var consumed = 14 + Header.BytesRead + Palette.NumberOfColors * 4;
        var gap = FileHeader.Offset - consumed;
        if (gap > 0)
        {
            DecodeLimits.Current.EnsureInputBytes(gap, "BMP header gap");
            Span<byte> skip = stackalloc byte[256];
            while (gap > 0)
            {
                var chunk = Math.Min(gap, skip.Length);
                stream.ReadExactly(skip[..chunk]);
                gap -= chunk;
            }
        }
        Body = Body.Read(Header, Palette, stream);
        return this;
    }

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="image">The image.</param>
    public override void Write(BinaryWriter stream, Image image)
    {
        LoadImage(image);
        FileHeader.Write(stream);
        Header.Write(stream);
        Body.Write(stream);
    }

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="animation">The animation.</param>
    public override void Write(BinaryWriter writer, Animation animation)
    {
        Write(writer, animation[0]);
    }

    /// <summary>
    /// Converts the file to an animation.
    /// </summary>
    /// <returns>The animation version of the file.</returns>
    protected override Animation ToAnimation()
    {
        return new Animation([ToImage()], 0);
    }

    /// <summary>
    /// Converts the file to an image.
    /// </summary>
    /// <returns>The image version of the file.</returns>
    protected override Image ToImage() =>
        Body.Decoded ?? new Image(Header.Width, Header.Height, Body.Data);

    /// <summary>
    /// Loads the image.
    /// </summary>
    /// <param name="image">The image.</param>
    private void LoadImage(Image image)
    {
        // 24-bit BGR rows are padded to a 4-byte stride (not PixelCount * 4).
        const int bytesPerPixel = 3;
        var rowStride = (image.Width * bytesPerPixel + 3) & ~3;
        var imageSize = rowStride * image.Height;
        FileHeader = new FileHeader(54 + imageSize, 54);
        Header = new Header(image.Width, image.Height, 24, imageSize, 0, 0, 0, 0, Compression.Rgb);
        Palette = new Palette(0, []);
        Body = new Body(image, Header);
    }
}
