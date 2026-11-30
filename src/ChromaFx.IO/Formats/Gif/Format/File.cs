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

using System.Text;
using ChromaFx.Core;
using ChromaFx.Core.Exceptions;
using ChromaFx.IO.Converters;
using ChromaFx.IO.Formats.Gif.Quantizers;

namespace ChromaFx.IO.Formats.Gif.Format;

/// <summary>
/// Gif file class
/// </summary>
/// <seealso cref="FileBase"/>
internal class File : FileBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="File"/> class.
    /// </summary>
    public File()
    {
        Frames = [];
        Quantizer = new OctreeQuantizer { TransparencyThreshold = TransparencyThreshold };
        BitDepth = (int)Math.Ceiling(Math.Log(Quality, 2));
    }

    /// <summary>
    /// Gets the application extension.
    /// </summary>
    /// <value>The application extension.</value>
    public ApplicationExtension AppExtension { get; private set; }

    /// <summary>
    /// Gets the bit depth.
    /// </summary>
    /// <value>The bit depth.</value>
    public int BitDepth { get; }

    /// <summary>
    /// Gets the color table.
    /// </summary>
    /// <value>The color table.</value>
    public ColorTable ColorTable { get; private set; }

    /// <summary>
    /// Gets the frames.
    /// </summary>
    /// <value>The frames.</value>
    public List<Frame> Frames { get; }

    /// <summary>
    /// Gets the graphics control extension.
    /// </summary>
    /// <value>The graphics control extension.</value>
    public GraphicsControl GraphicsControlExtension { get; private set; }

    /// <summary>
    /// Gets the header.
    /// </summary>
    /// <value>The header.</value>
    public FileHeader Header { get; private set; }

    /// <summary>
    /// Gets or sets the quality.
    /// </summary>
    /// <value>The quality.</value>
    public int Quality { get; set; } = 256;

    /// <summary>
    /// Gets or sets the quantizer.
    /// </summary>
    /// <value>The quantizer.</value>
    public OctreeQuantizer Quantizer { get; private set; }

    /// <summary>
    /// Gets the screen descriptor.
    /// </summary>
    /// <value>The screen descriptor.</value>
    public LogicalScreenDescriptor ScreenDescriptor { get; private set; }

    /// <summary>
    /// Gets or sets the transparency threshold.
    /// </summary>
    /// <value>The transparency threshold.</value>
    public byte TransparencyThreshold { get; set; } = 128;

    /// <summary>
    /// Decodes the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>This.</returns>
    public override FileBase Decode(Stream stream)
    {
        Header = FileHeader.Read(stream);
        ScreenDescriptor = LogicalScreenDescriptor.Read(stream);
        var limits = DecodeLimits.Current;
        limits.EnsureDimensions(ScreenDescriptor.Width, ScreenDescriptor.Height, "GIF");
        if (ScreenDescriptor.GlobalColorTablePresent)
        {
            ColorTable = ColorTable.Read(stream, ScreenDescriptor.GlobalColorTableSize);
        }
        var flag = stream.ReadByte();
        while (flag != SectionTypes.Terminator)
        {
            if (flag < 0)
                throw new ImageException("GIF stream ended before trailer.");

            if (flag == SectionTypes.ImageLabel)
            {
                limits.EnsureAnimationBudget(
                    ScreenDescriptor.Width,
                    ScreenDescriptor.Height,
                    Frames.Count + 1,
                    "GIF"
                );
                Frames.Add(
                    Frame.Read(
                        stream,
                        ColorTable,
                        GraphicsControlExtension,
                        ScreenDescriptor,
                        Frames
                    )
                );
                if (StopAfterFirstFrame)
                    return this;
            }
            else if (flag == SectionTypes.ExtensionIntroducer)
            {
                var labelByte = stream.ReadByte();
                if (labelByte < 0)
                    throw new ImageException("GIF stream ended inside extension.");
                var label = (SectionTypes)labelByte;
                if (label == SectionTypes.GraphicControlLabel)
                {
                    GraphicsControlExtension = GraphicsControl.Read(stream);
                }
                else if (label == SectionTypes.CommentLabel)
                {
                    Comment.Read(stream);
                }
                else if (label == SectionTypes.ApplicationExtensionLabel)
                {
                    var app = ApplicationExtension.Read(stream);
                    // Keep the first NETSCAPE loop block; ignore other app extensions.
                    if (app.IsNetscapeLoop && AppExtension is null)
                        AppExtension = app;
                }
                else if (label == SectionTypes.PlainTextLabel)
                {
                    PlainText.Read(stream);
                }
                else
                {
                    // Unknown extension: skip sub-blocks so the parser stays in sync.
                    SectionBase.SkipSubBlocks(stream);
                }
            }
            else if (flag == SectionTypes.EndIntroducer)
            {
                break;
            }
            else
            {
                throw new ImageException($"GIF unexpected block marker 0x{flag:X2}.");
            }

            flag = stream.ReadByte();
        }
        return this;
    }

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="animation">The animation.</param>
    /// <returns>True if it writes successfully, false otherwise.</returns>
    public override void Write(BinaryWriter writer, Animation animation)
    {
        EnsureGifDimensions(animation[0]);
        var quantized = Quantizer.Quantize(animation[0], Quality);
        LoadAnimation(animation, quantized);
        WriteToFile(writer);
    }

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="image">The image.</param>
    public override void Write(BinaryWriter stream, Image image)
    {
        EnsureGifDimensions(image);
        var quantized = Quantizer.Quantize(image, Quality);
        LoadImage(image, quantized);
        WriteToFile(stream);
    }

    private static void EnsureGifDimensions(Image image)
    {
        if (image.Width is <= 0 or > ushort.MaxValue || image.Height is <= 0 or > ushort.MaxValue)
            throw new ImageException("GIF dimensions must fit in 16 bits.");
    }

    /// <summary>
    /// Converts the file to an animation
    /// </summary>
    /// <returns>The animation version of the file</returns>
    protected override Animation ToAnimation()
    {
        var images = Frames
            .Select(x => new Image(ScreenDescriptor.Width, ScreenDescriptor.Height, x.Data))
            .ToList();
        var delays = Frames
            .Select(x =>
                (
                    x.GraphicsControl
                    ?? GraphicsControlExtension
                    ?? new GraphicsControl(0, 0, false, Enums.DisposalMethod.Undefined)
                ).Delay
            )
            .ToList();
        return new Animation(images, delays)
        {
            // No app extension → play once (browser default without NETSCAPE).
            RepeatCount = (ushort)(AppExtension?.RepeatCount ?? 1),
        };
    }

    /// <summary>
    /// Converts the file to an image.
    /// </summary>
    /// <returns>The image version of the file.</returns>
    protected override Image ToImage()
    {
        return new Image(ScreenDescriptor.Width, ScreenDescriptor.Height, Frames[0].Data);
    }

    /// <summary>
    /// Loads the animation.
    /// </summary>
    /// <param name="animation">The animation.</param>
    /// <param name="quantizedImage">The quantized image.</param>
    private void LoadAnimation(Animation animation, QuantizedImage quantizedImage)
    {
        var tempImage = animation[0];
        var transparencyIndex = quantizedImage.TransparentIndex;

        Header = new FileHeader();
        ScreenDescriptor = new LogicalScreenDescriptor(tempImage, transparencyIndex, BitDepth);
        Frames.Add(new Frame(tempImage, quantizedImage, BitDepth, animation.GetFrameDelayCs(0)));
        if (animation.Count > 1)
        {
            AppExtension = new ApplicationExtension(animation.RepeatCount, animation.Count);
            for (var x = 1; x < animation.Count; ++x)
            {
                quantizedImage = Quantizer.Quantize(animation[x], Quality);
                tempImage = animation[x];
                Frames.Add(
                    new Frame(tempImage, quantizedImage, BitDepth, animation.GetFrameDelayCs(x))
                );
            }
        }
    }

    /// <summary>
    /// Loads the image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="quantizedImage">The quantized image.</param>
    private void LoadImage(Image image, QuantizedImage quantizedImage)
    {
        Header = new FileHeader();
        ScreenDescriptor = new LogicalScreenDescriptor(
            image,
            quantizedImage.TransparentIndex,
            BitDepth
        );
        Frames.Add(new Frame(image, quantizedImage, BitDepth, 150));
    }

    private void WriteToFile(BinaryWriter writer)
    {
        using var writer2 = new EndianBinaryWriter(
            EndianBitConverterBase.LittleEndian,
            writer.BaseStream,
            Encoding.UTF8,
            leaveOpen: true
        );
        Header.Write(writer2);
        ScreenDescriptor.Write(writer2);
        if (Frames.Count > 1 && AppExtension is not null)
            AppExtension.Write(writer2);
        for (var x = 0; x < Frames.Count; ++x)
            Frames[x].Write(writer2);
        writer.Write(SectionTypes.EndIntroducer);
    }
}
