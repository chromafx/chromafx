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
using ChromaFx.IO.Formats.Jpeg.Format.Enums;
using ChromaFx.IO.Formats.Jpeg.Format.Segments;

namespace ChromaFx.IO.Formats.Jpeg.Format;

/// <summary>
/// JPEG file class
/// </summary>
/// <seealso cref="FileBase" />
internal class File : FileBase
{
    /// <summary>
    /// Gets the header.
    /// </summary>
    /// <value>
    /// The header.
    /// </value>
    public FileHeader Header { get; }

    /// <summary>
    /// Gets the segments.
    /// </summary>
    /// <value>
    /// The segments.
    /// </value>
    public List<SegmentBase> Segments { get; private set; }

    /// <summary>
    /// Gets the sof segment.
    /// </summary>
    /// <value>
    /// The sof segment.
    /// </value>
    public StartOfFrame SofSegment { get; }

    private Image _returnValue = new(1, 1);

    /// <summary>
    /// Decodes the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>
    /// This.
    /// </returns>
    public override FileBase Decode(Stream stream)
    {
        var metadata = ImageMetadataIO.ReadJpeg(stream, out var orientation);
        _returnValue = ExifOrientation.Apply(ReadSegments(stream), orientation);
        ImageMetadataIO.Attach(_returnValue, metadata);
        return this;
    }

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="image">The image.</param>
    /// <returns>
    /// True if it writes successfully, false otherwise.
    /// </returns>
    public override void Write(BinaryWriter stream, Image image) =>
        Write(stream, image, quality: 90, JpegSubsample.Ratio420);

    /// <summary>
    /// Writes the image as JPEG with the specified quality (default 4:2:0).
    /// </summary>
    public void Write(BinaryWriter stream, Image image, int quality) =>
        Write(stream, image, quality, JpegSubsample.Ratio420);

    /// <summary>
    /// Writes the image as JPEG with the specified quality and chroma subsampling.
    /// </summary>
    /// <param name="stream">The writer.</param>
    /// <param name="image">The image.</param>
    /// <param name="quality">JPEG quality (1–100).</param>
    /// <param name="subsample">Chroma subsampling.</param>
    public void Write(BinaryWriter stream, Image image, int quality, JpegSubsample subsample)
    {
        if (image.Width is <= 0 or > ushort.MaxValue || image.Height is <= 0 or > ushort.MaxValue)
            throw new ImageException("JPEG dimensions must fit in 16 bits.");

        new StartOfImage().Write(stream);
        ImageMetadataIO.WriteJpeg(stream, image.Metadata);
        var quantizationTableSegment = new DefineQuantizationTable(Math.Clamp(quality, 1, 100));
        quantizationTableSegment.Write(stream);
        new StartOfFrame(image, subsample).Write(stream);
        var huffmanTableSegment = new DefineHuffmanTable(null);
        huffmanTableSegment.Write(stream);
        new StartOfScan(image, huffmanTableSegment, quantizationTableSegment, subsample).Write(
            stream
        );
        new EndOfImage(null).Write(stream);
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
    /// <returns>
    /// The animation version of the file.
    /// </returns>
    protected override Animation ToAnimation()
    {
        return new Animation([ToImage()], 0);
    }

    /// <summary>
    /// Converts the file to an image.
    /// </summary>
    /// <returns>
    /// The image version of the file.
    /// </returns>
    protected override Image ToImage()
    {
        return _returnValue;
    }

    /// <summary>
    /// Loads the image.
    /// </summary>
    /// <param name="image">The image.</param>
    private static void LoadImage(Image image) { }

    private Image ReadSegments(Stream stream)
    {
        var bytes = new ByteBuffer(stream);
        Segments = [];
        var sosCount = 0;
        var maxScans = DecodeLimits.Current.MaxJpegScans;
        while (true)
        {
            var tempSegment = SegmentBase.Read(bytes, Segments);
            if (tempSegment == null)
                continue;
            if (tempSegment.Type == SegmentTypes.StartOfScan)
            {
                sosCount++;
                if (sosCount > maxScans)
                    throw new ImageException(
                        $"JPEG scan count {sosCount} exceeds MaxJpegScans {maxScans}."
                    );
            }
            tempSegment.Setup(Segments);
            if (!Segments.Contains(tempSegment))
                Segments.Add(tempSegment);
            if (tempSegment.Type == SegmentTypes.EndOfImage)
                break;
        }

        var startOfScanSegment = Segments.OfType<StartOfScan>().FirstOrDefault();
        return startOfScanSegment == null
            ? throw new ImageException("No scan information found.")
            : startOfScanSegment.Convert(_returnValue, Segments);
    }
}
