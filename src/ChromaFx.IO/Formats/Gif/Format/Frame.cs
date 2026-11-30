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

using System.Runtime.InteropServices;
using ChromaFx.Core;
using ChromaFx.Core.Exceptions;
using ChromaFx.IO.Formats.Gif.Format.Enums;
using ChromaFx.IO.Formats.Gif.Quantizers;

namespace ChromaFx.IO.Formats.Gif.Format;

/// <summary>
/// Frame data holder
/// </summary>
/// <seealso cref="SectionBase" />
/// <remarks>
/// Initializes a new instance of the <see cref="Frame" /> class.
/// </remarks>
/// <param name="graphicsControl">The graphics control.</param>
/// <param name="descriptor">The descriptor.</param>
/// <param name="localColorTable">The local color table.</param>
/// <param name="indices">The indices.</param>
/// <param name="data">The data.</param>
internal class Frame(
    GraphicsControl graphicsControl,
    ImageDescriptor descriptor,
    ColorTable localColorTable,
    FrameIndices indices,
    byte[] data
) : SectionBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Frame"/> class.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="quantizedImage">The quantized image.</param>
    /// <param name="bitDepth">The bit depth.</param>
    /// <param name="delay">The delay.</param>
    public Frame(Image image, QuantizedImage quantizedImage, int bitDepth, short delay)
        : this(
            new GraphicsControl(image, quantizedImage, delay),
            new ImageDescriptor(image, bitDepth),
            new ColorTable(quantizedImage, bitDepth),
            new FrameIndices(quantizedImage, bitDepth),
            null
        ) { }

    /// <summary>
    /// Gets or sets the data.
    /// </summary>
    /// <value>
    /// The data.
    /// </value>
    public byte[] Data { get; } = data;

    /// <summary>
    /// Gets or sets the descriptor.
    /// </summary>
    /// <value>
    /// The descriptor.
    /// </value>
    public ImageDescriptor Descriptor { get; set; } = descriptor;

    /// <summary>
    /// Gets the graphics control.
    /// </summary>
    /// <value>
    /// The graphics control.
    /// </value>
    public GraphicsControl GraphicsControl { get; } = graphicsControl;

    /// <summary>
    /// Gets or sets the indices.
    /// </summary>
    /// <value>
    /// The indices.
    /// </value>
    public FrameIndices Indices { get; set; } = indices;

    /// <summary>
    /// Gets or sets the color table using.
    /// </summary>
    /// <value>
    /// The color table using.
    /// </value>
    public ColorTable LocalColorTable { get; set; } = localColorTable;

    /// <summary>
    /// Reads from the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="globalColorTable">The global color table.</param>
    /// <param name="graphicsControl">The graphics control.</param>
    /// <param name="screenDescriptor">The screen descriptor.</param>
    /// <param name="frames">The frames.</param>
    /// <returns>
    /// The resulting frame.
    /// </returns>
    public static Frame Read(
        Stream stream,
        ColorTable globalColorTable,
        GraphicsControl graphicsControl,
        LogicalScreenDescriptor screenDescriptor,
        List<Frame> frames
    )
    {
        var tempDescriptor = ImageDescriptor.Read(stream);
        if (tempDescriptor.Width <= 0 || tempDescriptor.Height <= 0)
            throw new ImageException("GIF frame dimensions must be positive.");
        if (
            tempDescriptor.Left < 0
            || tempDescriptor.Top < 0
            || tempDescriptor.Left + tempDescriptor.Width > screenDescriptor.Width
            || tempDescriptor.Top + tempDescriptor.Height > screenDescriptor.Height
        )
            throw new ImageException("GIF frame extends outside the logical screen.");
        DecodeLimits.Current.EnsureDimensions(
            tempDescriptor.Width,
            tempDescriptor.Height,
            "GIF frame"
        );
        var localColorTable =
            tempDescriptor.LocalColorTableExists
                ? ColorTable.Read(stream, tempDescriptor.LocalColorTableSize)
            : globalColorTable
                ?? throw new ImageException("GIF frame has no color table.");
        var tempIndices = FrameIndices.Read(stream, tempDescriptor);

        var data = ReadFrameColors(
            tempIndices,
            localColorTable,
            graphicsControl,
            tempDescriptor,
            screenDescriptor,
            frames
        );

        Skip(stream, 0);

        // Drop LZW index buffer after RGBA composite — decode only needs Data afterward.
        return new Frame(
            graphicsControl,
            tempDescriptor,
            localColorTable,
            new FrameIndices([], 0),
            data
        );
    }

    /// <summary>
    /// Writes to the specified writer.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <returns>
    /// True if it writes successfully, false otherwise
    /// </returns>
    public override bool Write(EndianBinaryWriter writer)
    {
        GraphicsControl.Write(writer);
        Descriptor.Write(writer);
        LocalColorTable.Write(writer);
        Indices.Write(writer);
        return true;
    }

    private static byte[] ReadFrameColors(
        FrameIndices indices,
        ColorTable colorTable,
        GraphicsControl graphicsControl,
        ImageDescriptor descriptor,
        LogicalScreenDescriptor screenDescriptor,
        List<Frame> frames
    )
    {
        int imageWidth = screenDescriptor.Width;
        int imageHeight = screenDescriptor.Height;
        var currentFrame = new byte[imageWidth * imageHeight * 4];
        if (
            frames.Count > 0
            && graphicsControl != null
            && graphicsControl.DisposalMethod == DisposalMethod.RestoreToPrevious
        )
        {
            Array.Copy(frames[^1].Data, currentFrame, currentFrame.Length);
        }

        var currentFrameU32 = MemoryMarshal.Cast<byte, uint>(currentFrame.AsSpan());

        // Precompute opaque RGBA for each palette index (bit-identical to per-pixel *3 loads).
        Span<uint> lut = stackalloc uint[256];
        var table = colorTable.Data;
        var colorCount = Math.Min(256, table.Length / 3);
        for (var c = 0; c < colorCount; c++)
        {
            var o = c * 3;
            lut[c] = table[o] | ((uint)table[o + 1] << 8) | ((uint)table[o + 2] << 16) | 0xFF00_0000u;
        }

        var hasTransparency =
            graphicsControl is { TransparencyFlag: true };
        var transparentIndex = hasTransparency ? graphicsControl.TransparencyIndex : -1;

        int i = 0;
        var interlacePass = 0;
        var interlaceIncrement = 8;
        var interlaceY = 0;

        for (int y = descriptor.Top; y < descriptor.Top + descriptor.Height; y++)
        {
            int writeY;
            if (descriptor.Interlace)
            {
                if (interlaceY >= descriptor.Height)
                {
                    interlacePass++;
                    switch (interlacePass)
                    {
                        case 1:
                            interlaceY = 4;
                            break;

                        case 2:
                            interlaceY = 2;
                            interlaceIncrement = 4;
                            break;

                        case 3:
                            interlaceY = 1;
                            interlaceIncrement = 2;
                            break;
                    }
                }

                writeY = interlaceY + descriptor.Top;

                interlaceY += interlaceIncrement;
            }
            else
            {
                writeY = y;
            }

            var rowBase = writeY * imageWidth;
            for (int x = descriptor.Left; x < descriptor.Left + descriptor.Width; x++)
            {
                int index = indices.Indices[i];

                if (!hasTransparency || index != transparentIndex)
                    currentFrameU32[rowBase + x] = lut[index];

                i++;
            }
        }
        return currentFrame;
    }
}
