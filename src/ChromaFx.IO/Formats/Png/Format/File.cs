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
using ChromaFx.IO.Formats.Png.Format.Helpers;

namespace ChromaFx.IO.Formats.Png.Format;

/// <summary>
/// PNG File
/// </summary>
/// <seealso cref="FileBase" />
internal class File : FileBase
{
    private readonly List<byte[]> _idatParts = [];
    private long _idatTotalBytes;

    /// <summary>
    /// Initializes a new instance of the <see cref="File" /> class.
    /// </summary>
    public File() =>
        ChunkActions = new Dictionary<ChunkTypes, Action<Chunk>>
        {
            [ChunkTypes.Header] = ReadHeader,
            [ChunkTypes.Physical] = _ => { },
            [ChunkTypes.Palette] = ReadPalette,
            [ChunkTypes.TransparencyInfo] = ReadAlphaPalette,
            [ChunkTypes.Text] = ReadText,
            [ChunkTypes.IsoText] = ReadText,
            [ChunkTypes.End] = _ => { },
            [ChunkTypes.Data] = ReadData,
        };

    /// <summary>
    /// Gets the alpha palette.
    /// </summary>
    /// <value>
    /// The alpha palette.
    /// </value>
    public Palette AlphaPalette { get; private set; }

    /// <summary>
    /// Gets the data.
    /// </summary>
    /// <value>
    /// The data.
    /// </value>
    public Data Data { get; private set; }

    private int _orientation = 1;

    /// <summary>
    /// Gets the file end.
    /// </summary>
    /// <value>
    /// The file end.
    /// </value>
    public FileEnd FileEnd { get; private set; }

    /// <summary>
    /// Gets or sets the file header.
    /// </summary>
    /// <value>
    /// The file header.
    /// </value>
    public FileHeader FileHeader { get; private set; }

    /// <summary>
    /// Gets the header.
    /// </summary>
    /// <value>
    /// The header.
    /// </value>
    public Header Header { get; private set; }

    /// <summary>
    /// Gets the palette.
    /// </summary>
    /// <value>
    /// The palette.
    /// </value>
    public Palette Palette { get; private set; }

    /// <summary>
    /// Gets the properties.
    /// </summary>
    /// <value>
    /// The properties.
    /// </value>
    public List<Property> Properties { get; } = [];

    /// <summary>
    /// Gets or sets the chunk actions.
    /// </summary>
    /// <value>
    /// The chunk actions.
    /// </value>
    private Dictionary<ChunkTypes, Action<Chunk>> ChunkActions { get; }

    private ImageMetadata _metadata = new();

    /// <summary>
    /// Decodes the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>
    /// This.
    /// </returns>
    public override FileBase Decode(Stream stream)
    {
        _idatParts.Clear();
        _idatTotalBytes = 0;
        Data = null;
        _metadata = ImageMetadataIO.ReadPng(stream, out _orientation);
        FileHeader = FileHeader.Read(stream);
        var chunks = ReadChunks(stream);
        ParseChunks(chunks);
        FinalizeIdat();
        return this;
    }

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="animation">The animation.</param>
    /// <returns>
    /// True if it writes successfully, false otherwise.
    /// </returns>
    public override void Write(BinaryWriter writer, Animation animation)
    {
        Write(writer, animation[0]);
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
        ((Chunk)Header).Write(stream);
        ImageMetadataIO.WritePngAncillary(stream, image.Metadata);
        ((Chunk)Data).Write(stream);
        ((Chunk)FileEnd).Write(stream);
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
        var image = ExifOrientation.Apply(Data.Parse(Header, Palette, AlphaPalette), _orientation);
        ImageMetadataIO.Attach(image, _metadata);
        return image;
    }

    /// <summary>
    /// Provides public access to the image conversion.
    /// </summary>
    /// <returns>
    /// The image version of the file.
    /// </returns>
    public Image GetImage()
    {
        return ToImage();
    }

    /// <summary>
    /// Loads the image.
    /// </summary>
    /// <param name="image">The image.</param>
    private void LoadImage(Image image)
    {
        FileHeader = new FileHeader();
        Header = new Header(image);
        Data = new Data(image);
        FileEnd = new FileEnd();
    }

    /// <summary>
    /// Parses the chunks.
    /// </summary>
    /// <param name="chunks">The chunks.</param>
    private void ParseChunks(IEnumerable<Chunk> chunks)
    {
        foreach (var currentChunk in chunks)
        {
            if (ChunkActions.TryGetValue(currentChunk.Type, out Action<Chunk> value))
            {
                value(currentChunk);
            }
        }
    }

    /// <summary>
    /// Reads the alpha palette.
    /// </summary>
    /// <param name="obj">The object.</param>
    private void ReadAlphaPalette(Chunk obj)
    {
        AlphaPalette = obj;
    }

    /// <summary>Rejects pathological PNGs with millions of tiny chunks.</summary>
    private const int MaxChunks = 65_536;

    /// <summary>Soft ceiling on IDAT fragment count (still bounded by MaxInputBytes).</summary>
    private const int MaxIdatParts = 4_096;

    /// <summary>
    /// Reads the chunks.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>A list of chunks from the stream</returns>
    private static List<Chunk> ReadChunks(Stream stream)
    {
        var results = new List<Chunk>();
        while (true)
        {
            if (results.Count >= MaxChunks)
                throw new ImageException($"PNG chunk count exceeds limit {MaxChunks}.");
            var tempChunk = Chunk.Read(stream);
            if (tempChunk == null)
                break;
            results.Add(tempChunk);
            if (tempChunk.Type == ChunkTypes.End)
                break;
        }
        return results;
    }

    /// <summary>
    /// Reads the data.
    /// </summary>
    /// <param name="obj">The object.</param>
    private void ReadData(Chunk obj)
    {
        var limits = DecodeLimits.Current;
        var next = _idatTotalBytes + obj.Data.Length;
        // Cap compressed IDAT by MaxInputBytes (or MaxChunkBytes * 4 as a soft ceiling).
        var maxIdat = Math.Min(limits.MaxInputBytes, (long)limits.MaxChunkBytes * 4);
        if (next > maxIdat)
            throw new ImageException($"PNG IDAT size {next} exceeds limit {maxIdat}.");
        if (_idatParts.Count >= MaxIdatParts)
            throw new ImageException($"PNG IDAT fragment count exceeds limit {MaxIdatParts}.");
        _idatParts.Add(obj.Data);
        _idatTotalBytes = next;
    }

    private void FinalizeIdat()
    {
        if (_idatParts.Count == 0)
            throw new ImageException("PNG is missing IDAT data.");
        if (_idatParts.Count == 1)
        {
            Data = new Data(_idatParts[0]);
            return;
        }

        var combined = GC.AllocateUninitializedArray<byte>((int)_idatTotalBytes);
        var offset = 0;
        foreach (var part in _idatParts)
        {
            Buffer.BlockCopy(part, 0, combined, offset, part.Length);
            offset += part.Length;
        }
        Data = new Data(combined);
    }

    /// <summary>
    /// Reads the header.
    /// </summary>
    /// <param name="obj">The object.</param>
    private void ReadHeader(Chunk obj)
    {
        if (obj.Data is not { Length: >= 13 })
            throw new ImageException("PNG IHDR is truncated.");
        Header = obj;
        DecodeLimits.Current.EnsureDimensions(Header.Width, Header.Height, "PNG");
        if (Header.InterlaceMethod != 0)
            throw new ImageException("PNG interlacing is not supported.");
        if (Header.CompressionMethod != 0 || Header.FilterMethod != 0)
            throw new ImageException("PNG compression/filter method is not supported.");
    }

    /// <summary>
    /// Reads the palette.
    /// </summary>
    /// <param name="obj">The object.</param>
    private void ReadPalette(Chunk obj)
    {
        Palette = obj;
    }

    /// <summary>
    /// Reads the text.
    /// </summary>
    /// <param name="obj">The object.</param>
    private void ReadText(Chunk obj)
    {
        Properties.Add(obj);
    }
}
