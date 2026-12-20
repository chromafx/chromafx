/*
Copyright 2023 Ho Tzin Mein

Licensed under the Apache License, Version 2.0 (the "License");
you may not use this file except in compliance with the License.
You may obtain a copy of the License at

    http://www.apache.org/licenses/LICENSE-2.0

Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS,
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
See the License for the specific language governing permissions and
limitations under the License.
*/

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using ChromaFx.Core;
using ChromaFx.Core.Exceptions;
using ChromaFx.IO.Formats.Jpeg.Format.Enums;

namespace ChromaFx.IO.Formats.Jpeg.Format.Segments;

/// <summary>
/// Start of scan segment
/// </summary>
/// <seealso cref="SegmentBase"/>
internal class StartOfScan : SegmentBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StartOfScan"/> class.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    public StartOfScan(ByteBuffer bytes)
        : base(SegmentTypes.StartOfScan, bytes)
    {
        _progressiveCoefficients = new Block[MaximumNumberComponents][];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StartOfScan"/> class.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="defineHuffmanTableSegment">The define huffman table segment.</param>
    /// <param name="defineQuantizationTableSegment">The define quantization table segment.</param>
    /// <param name="subsample">Chroma subsampling for encode.</param>
    public StartOfScan(
        Image image,
        DefineHuffmanTable defineHuffmanTableSegment,
        DefineQuantizationTable defineQuantizationTableSegment,
        JpegSubsample subsample = JpegSubsample.Ratio420
    )
        : base(SegmentTypes.StartOfScan, null)
    {
        Image = image;
        DefineHuffmanTableSegment = defineHuffmanTableSegment;
        DefineQuantizationTableSegment = defineQuantizationTableSegment;
        Subsample = subsample;
        // Encode path does not use progressive coefficient storage.
        _progressiveCoefficients = null!;
    }

    /// <summary>
    /// Gets the encode chroma subsampling.
    /// </summary>
    public JpegSubsample Subsample { get; } = JpegSubsample.Ratio420;

    /// <summary>
    /// Gets or sets the image.
    /// </summary>
    /// <value>The image.</value>
    public Image Image { get; set; }

    /// <summary>
    /// Gets or sets the define huffman table segment.
    /// </summary>
    /// <value>The define huffman table segment.</value>
    private DefineHuffmanTable DefineHuffmanTableSegment { get; }

    /// <summary>
    /// Gets or sets the define quantization table segment.
    /// </summary>
    /// <value>The define quantization table segment.</value>
    private DefineQuantizationTable DefineQuantizationTableSegment { get; }

    /// <summary>
    /// The grey image
    /// </summary>
    public GreyImage Img1;

    private const int AcTable = 1;
    private const int DcTable = 0;
    private const int MaximumNumberComponents = 4;

    private const int MaximumTh = 3;

    private static readonly int[] Unzig =
    [
        0,
        1,
        8,
        16,
        9,
        2,
        3,
        10,
        17,
        24,
        32,
        25,
        18,
        11,
        4,
        5,
        12,
        19,
        26,
        33,
        40,
        48,
        41,
        34,
        27,
        20,
        13,
        6,
        7,
        14,
        21,
        28,
        35,
        42,
        49,
        56,
        57,
        50,
        43,
        36,
        29,
        22,
        15,
        23,
        30,
        37,
        44,
        51,
        58,
        59,
        52,
        45,
        38,
        31,
        39,
        46,
        53,
        60,
        61,
        54,
        47,
        55,
        62,
        63,
    ];

    private readonly byte[] _bitCount =
    [
        0,
        1,
        2,
        2,
        3,
        3,
        3,
        3,
        4,
        4,
        4,
        4,
        4,
        4,
        4,
        4,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        5,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        6,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        7,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
        8,
    ];

    /// <summary>
    /// The sos header for y cb cr
    /// </summary>
    private readonly byte[] _sosHeaderYCbCr =
    [
        0xff,
        0xda,
        0x00,
        0x0c,
        0x03,
        0x01,
        0x00,
        0x02,
        0x11,
        0x03,
        0x11,
        0x00,
        0x3f,
        0x00,
    ];

    private uint _bits;
    private ushort _endOfBlockRun;
    private YCbCrImage _img3;
    private uint _nBits;
    private readonly Block[][] _progressiveCoefficients;
    private long _progressiveBlockTotal;

    private readonly Block _baselineBlock = new();
    private readonly int[] _dc = new int[MaximumNumberComponents];
    private byte[] _emitBuffer = ArrayPool<byte>.Shared.Rent(65536);
    private int _emitLength;

    // BT.601 fixed-point (scale 16), matching YCbCr double coefficients.
    private const int YR = 19595;
    private const int YG = 38470;
    private const int YB = 7471;
    private const int CbR = -11059;
    private const int CbG = -21709;
    private const int CbB = 32768;
    private const int CrR = 32768;
    private const int CrG = -27439;
    private const int CrB = -5329;

    /// <summary>
    /// Converts the scan information into an image
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="segments">The segments.</param>
    /// <returns>The resulting image</returns>
    public Image Convert(Image image, IEnumerable<SegmentBase> segments)
    {
        var frame = segments.OfType<StartOfFrame>().FirstOrDefault();
        if (Img1 != null)
        {
            return Img1.Convert(frame.Width, frame.Height, image, segments);
        }

        if (_img3 != null)
        {
            return _img3.Convert(frame.Width, frame.Height, image, segments);
        }
        return image;
    }

    /// <summary>
    /// Setups the specified segments.
    /// </summary>
    /// <param name="segments">The segments.</param>
    /// <exception cref="Exception">
    /// missing SOF marker or SOS has wrong length or SOS length inconsistent with number of
    /// components or Unknown component selector or Repeated component selector or bad Td value
    /// or bad Ta value or Total sampling factors too large. or bad spectral selection bounds or
    /// progressive AC coefficients for more than one component or bad successive approximation
    /// values or Excessive DC component or Too many components or Too many components or Bad RST marker
    /// </exception>
    public override void Setup(IEnumerable<SegmentBase> segments)
    {
        Length = GetLength(Bytes);
        var n = Length;
        var startOfFrameSegment = segments.OfType<StartOfFrame>().FirstOrDefault();
        var defineHuffmanTableSegment = segments.OfType<DefineHuffmanTable>().FirstOrDefault();
        var defineRestartIntervalSegment =
            segments.OfType<DefineRestartInterval>().FirstOrDefault()
            ?? new DefineRestartInterval(null);
        var defineQuantizationTableSegment = segments
            .OfType<DefineQuantizationTable>()
            .FirstOrDefault();
        if (startOfFrameSegment == null)
            throw new ImageException("JPEG missing SOF marker.");
        if (defineHuffmanTableSegment is null)
            throw new ImageException("JPEG missing Huffman tables (DHT) before SOS.");
        if (defineQuantizationTableSegment is null)
            throw new ImageException("JPEG missing quantization tables (DQT) before SOS.");

        if (n < 6 || 4 + 2 * (int)startOfFrameSegment.TypeOfImage < n || n % 2 != 0)
        {
            throw new Exception("SOS has wrong length");
        }

        Bytes.ReadFull(TempData, 0, n);
        var lnComp = TempData[0];

        if (n != 4 + 2 * lnComp)
        {
            throw new Exception("SOS length inconsistent with number of components");
        }

        var scan = new Scan[MaximumNumberComponents];
        var totalHv = 0;

        for (var i = 0; i < lnComp; i++)
        {
            int cs = TempData[1 + 2 * i];
            var compIndex = -1;
            for (var j = 0; j < (int)startOfFrameSegment.TypeOfImage; j++)
            {
                var compv = startOfFrameSegment.Components[j];
                if (cs == compv.ComponentIdentifier)
                {
                    compIndex = j;
                }
            }

            if (compIndex < 0)
            {
                throw new Exception("Unknown component selector");
            }

            scan[i].ComponentIndex = (byte)compIndex;
            for (var j = 0; j < i; j++)
            {
                if (scan[i].ComponentIndex == scan[j].ComponentIndex)
                {
                    throw new Exception("Repeated component selector");
                }
            }

            totalHv +=
                startOfFrameSegment.Components[compIndex].HorizontalSamplingFactor
                * startOfFrameSegment.Components[compIndex].VerticalSamplingFactor;

            scan[i].Td = (byte)(TempData[2 + 2 * i] >> 4);
            if (scan[i].Td > MaximumTh)
            {
                throw new Exception("bad Td value");
            }

            scan[i].Ta = (byte)(TempData[2 + 2 * i] & 0x0f);
            if (scan[i].Ta > MaximumTh)
            {
                throw new Exception("bad Ta value");
            }
        }

        if (startOfFrameSegment.TypeOfImage != ImageType.GreyScale && totalHv > 10)
        {
            throw new Exception("Total sampling factors too large.");
        }

        var zigStart = 0;
        var zigEnd = Block.BlockSize - 1;
        var ah = 0;
        var al = 0;

        if (startOfFrameSegment.Progressive)
        {
            zigStart = TempData[1 + 2 * lnComp];
            zigEnd = TempData[2 + 2 * lnComp];
            ah = TempData[3 + 2 * lnComp] >> 4;
            al = TempData[3 + 2 * lnComp] & 0x0f;

            if ((zigStart == 0 && zigEnd != 0) || zigStart > zigEnd || zigEnd >= Block.BlockSize)
            {
                throw new Exception("bad spectral selection bounds");
            }

            if (zigStart != 0 && lnComp != 1)
            {
                throw new Exception("progressive AC coefficients for more than one component");
            }

            if (ah != 0 && ah != al + 1)
            {
                throw new Exception("bad successive approximation values");
            }
        }

        var h0 = startOfFrameSegment.Components[0].HorizontalSamplingFactor;
        var v0 = startOfFrameSegment.Components[0].VerticalSamplingFactor;
        var mxx = (startOfFrameSegment.Width + 8 * h0 - 1) / (8 * h0);
        var myy = (startOfFrameSegment.Height + 8 * v0 - 1) / (8 * v0);

        DecodeLimits.Current.EnsureDimensions(
            startOfFrameSegment.Width,
            startOfFrameSegment.Height,
            "JPEG"
        );

        if (Img1 == null && _img3 == null)
        {
            MakeImg(mxx, myy, startOfFrameSegment);
        }

        if (startOfFrameSegment.Progressive)
        {
            for (var i = 0; i < lnComp; i++)
            {
                int compIndex = scan[i].ComponentIndex;
                if (_progressiveCoefficients[compIndex] == null)
                {
                    long blockCount =
                        (long)mxx
                        * myy
                        * startOfFrameSegment.Components[compIndex].HorizontalSamplingFactor
                        * startOfFrameSegment.Components[compIndex].VerticalSamplingFactor;
                    // Cap total progressive blocks across components: allow up to MaxPixels / 64 per component.
                    var componentCount = Math.Max(1, startOfFrameSegment.Components.Length);
                    var maxBlocksPerComponent = DecodeLimits.Current.MaxPixels / 64;
                    var maxBlocks =
                        maxBlocksPerComponent > long.MaxValue / componentCount
                            ? long.MaxValue
                            : maxBlocksPerComponent * componentCount;
                    if (
                        blockCount < 0
                        || blockCount > maxBlocks
                        || _progressiveBlockTotal > maxBlocks - blockCount
                    )
                        throw new ImageException(
                            $"JPEG progressive coefficient storage exceeds DecodeLimits.MaxPixels ({DecodeLimits.Current.MaxPixels})."
                        );
                    _progressiveBlockTotal += blockCount;
                    var count = (int)blockCount;
                    var slab = new int[checked(count * Block.BlockSize)];
                    var blocks = new Block[count];
                    for (var j = 0; j < count; j++)
                        blocks[j] = new Block(slab, j * Block.BlockSize);
                    _progressiveCoefficients[compIndex] = blocks;
                }
            }
        }

        Bytes.ResetBits();

        var mcu = 0;
        byte expectedRst = SegmentTypes.Restart0;

        Block b;
        Array.Clear(_dc);
        var dc = _dc;

        int bx,
            by;

        // A non-interleaved scan codes one block per MCU over the component's own block grid.
        var scanComponent = startOfFrameSegment.Components[scan[0].ComponentIndex];
        var scanCols =
            lnComp == 1
                ? Math.Min(
                    mxx * scanComponent.HorizontalSamplingFactor,
                    (startOfFrameSegment.Width + 7) / 8
                )
                : mxx;
        var scanRows =
            lnComp == 1
                ? Math.Min(
                    myy * scanComponent.VerticalSamplingFactor,
                    (startOfFrameSegment.Height + 7) / 8
                )
                : myy;

        for (var my = 0; my < scanRows; my++)
        {
            for (var mx = 0; mx < scanCols; mx++)
            {
                for (var i = 0; i < lnComp; i++)
                {
                    int compIndex = scan[i].ComponentIndex;
                    var hi = startOfFrameSegment.Components[compIndex].HorizontalSamplingFactor;
                    var vi = startOfFrameSegment.Components[compIndex].VerticalSamplingFactor;
                    var qt = defineQuantizationTableSegment.Quant[
                        startOfFrameSegment.Components[compIndex].QuatizationTableDestSelector
                    ];

                    var blocksPerMcu = lnComp == 1 ? 1 : hi * vi;
                    for (var j = 0; j < blocksPerMcu; j++)
                    {
                        if (lnComp != 1)
                        {
                            bx = hi * mx + j % hi;
                            by = vi * my + j / hi;
                        }
                        else
                        {
                            bx = mx;
                            by = my;
                        }
                        if (startOfFrameSegment.Progressive)
                            b = _progressiveCoefficients[compIndex][by * mxx * hi + bx];
                        else
                        {
                            b = _baselineBlock;
                            b.Clear();
                        }

                        if (ah != 0)
                        {
                            Refine(
                                b,
                                defineHuffmanTableSegment.HuffmanCodes[AcTable, scan[i].Ta],
                                zigStart,
                                zigEnd,
                                1 << al
                            );
                        }
                        else
                        {
                            var zig = zigStart;
                            if (zig == 0)
                            {
                                zig++;
                                var value = defineHuffmanTableSegment
                                    .HuffmanCodes[DcTable, scan[i].Td]
                                    .DecodeHuffman(Bytes);
                                if (value > 16)
                                {
                                    throw new Exception("Excessive DC component");
                                }

                                var dcDelta = Bytes.ReceiveExtend(value);
                                dc[compIndex] += dcDelta;
                                b[0] = dc[compIndex] << al;
                            }

                            if (zig <= zigEnd && _endOfBlockRun > 0)
                            {
                                _endOfBlockRun--;
                            }
                            else
                            {
                                var huffv = defineHuffmanTableSegment.HuffmanCodes[
                                    AcTable,
                                    scan[i].Ta
                                ];
                                for (; zig <= zigEnd; zig++)
                                {
                                    var value = huffv.DecodeHuffman(Bytes);
                                    var val0 = (byte)(value >> 4);
                                    var val1 = (byte)(value & 0x0f);
                                    if (val1 != 0)
                                    {
                                        zig += val0;
                                        if (zig > zigEnd)
                                            break;

                                        var ac = Bytes.ReceiveExtend(val1);
                                        b[Unzig[zig]] = ac << al;
                                    }
                                    else
                                    {
                                        if (val0 != 0x0f)
                                        {
                                            _endOfBlockRun = (ushort)(1 << val0);
                                            if (val0 != 0)
                                            {
                                                _endOfBlockRun |= (ushort)Bytes.DecodeBits(val0);
                                            }
                                            _endOfBlockRun--;
                                            break;
                                        }
                                        zig += 0x0f;
                                    }
                                }
                            }
                        }

                        if (startOfFrameSegment.Progressive)
                        {
                            if (zigEnd != Block.BlockSize - 1 || al != 0)
                            {
                                _progressiveCoefficients[compIndex][by * mxx * hi + bx] = b;
                                continue;
                            }
                        }
                        var coefficients = b.Data;
                        var coeffBase = b.Offset;
                        var quant = qt.Data;
                        for (var zig = 0; zig < Block.BlockSize; zig++)
                            coefficients[coeffBase + Unzig[zig]] *= quant[zig];

                        Idct.Transform(b);
                        byte[] dst;
                        int offset;
                        int stride;
                        if (startOfFrameSegment.TypeOfImage == ImageType.GreyScale)
                        {
                            dst = Img1.Pixels;
                            stride = Img1.Stride;
                            offset = Img1.Offset + 8 * (by * Img1.Stride + bx);
                        }
                        else
                        {
                            switch (compIndex)
                            {
                                case 0:
                                    dst = _img3.YPixels;
                                    stride = _img3.YStride;
                                    offset = _img3.YOffset + 8 * (by * _img3.YStride + bx);
                                    break;

                                case 1:
                                    dst = _img3.CbPixels;
                                    stride = _img3.CStride;
                                    offset = _img3.COffset + 8 * (by * _img3.CStride + bx);
                                    break;

                                case 2:
                                    dst = _img3.CrPixels;
                                    stride = _img3.CStride;
                                    offset = _img3.COffset + 8 * (by * _img3.CStride + bx);
                                    break;

                                case 3:
                                    throw new Exception("Too many components");

                                default:
                                    throw new Exception("Too many components");
                            }
                        }

                        StoreBlockClamped(coefficients.AsSpan(coeffBase, Block.BlockSize), dst, offset, stride);
                    }
                }

                mcu++;

                if (
                    defineRestartIntervalSegment.RestartInterval > 0
                    && mcu % defineRestartIntervalSegment.RestartInterval == 0
                    && mcu < scanCols * scanRows
                )
                {
                    Bytes.ReadFull(TempData, 0, 2);
                    if (TempData[0] != 0xff || TempData[1] != expectedRst)
                    {
                        throw new Exception("Bad RST marker");
                    }

                    expectedRst++;
                    if (expectedRst == SegmentTypes.Restart7 + 1)
                    {
                        expectedRst = SegmentTypes.Restart0;
                    }
                    Bytes.ResetBits();
                    Array.Clear(dc);
                    _endOfBlockRun = 0;
                }
            }
        }
    }

    /// <summary>
    /// Writes the information to the specified writer.
    /// </summary>
    /// <param name="writer">The binary writer.</param>
    public override void Write(BinaryWriter writer)
    {
        try
        {
            writer.Write(_sosHeaderYCbCr, 0, _sosHeaderYCbCr.Length);
            _emitLength = 0;
            _bits = 0;
            _nBits = 0;
            if (Subsample == JpegSubsample.Ratio420)
                Encode420();
            else
                Encode444();
            Emit(0x7f, 7);
            FlushEmit(writer);
        }
        finally
        {
            if (_emitBuffer.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(_emitBuffer);
                _emitBuffer = [];
            }
        }
    }

    private static int Div(int a, int b)
    {
        if (a >= 0)
            return (a + (b >> 1)) / b;
        else
            return -((-a + (b >> 1)) / b);
    }

    private void Emit(uint bits, uint nBits)
    {
        nBits += this._nBits;
        bits <<= (int)(32 - nBits);
        bits |= this._bits;
        while (nBits >= 8)
        {
            var b = (byte)(bits >> 24);
            WriteEmitByte(b);
            if (b == 0xff)
                WriteEmitByte(0x00);
            bits <<= 8;
            nBits -= 8;
        }
        this._bits = bits;
        this._nBits = nBits;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void WriteEmitByte(byte value)
    {
        if (_emitLength >= _emitBuffer.Length)
        {
            var grown = ArrayPool<byte>.Shared.Rent(_emitBuffer.Length * 2);
            _emitBuffer.AsSpan(0, _emitLength).CopyTo(grown);
            ArrayPool<byte>.Shared.Return(_emitBuffer);
            _emitBuffer = grown;
        }
        _emitBuffer[_emitLength++] = value;
    }

    private void FlushEmit(BinaryWriter writer)
    {
        if (_emitLength > 0)
            writer.Write(_emitBuffer, 0, _emitLength);
        _emitLength = 0;
    }

    private void EmitHuff(HuffmanIndex h, int v)
    {
        var x = DefineHuffmanTableSegment.HuffmanLookUpTables[(int)h].Values[v];
        Emit(x & ((1 << 24) - 1), x >> 24);
    }

    private void EmitHuffRle(HuffmanIndex h, int runLength, int v)
    {
        var a = v;
        var b = v;
        if (a < 0)
        {
            a = -v;
            b = v - 1;
        }
        uint nBits;
        if (a < 0x100)
            nBits = _bitCount[a];
        else
            nBits = 8 + (uint)_bitCount[a >> 8];

        EmitHuff(h, (int)((uint)(runLength << 4) | nBits));
        if (nBits > 0)
            Emit((uint)b & (uint)((1 << (int)nBits) - 1), nBits);
    }

    private void Encode444()
    {
        var b = new Block();
        var cb = new Block();
        var cr = new Block();
        int prevDcy = 0,
            prevDcCb = 0,
            prevDcCr = 0;

        for (var y = 0; y < Image.Height; y += 8)
        {
            for (var x = 0; x < Image.Width; x += 8)
            {
                ToYCbCr(x, y, b, cb, cr);
                prevDcy = WriteBlock(b, 0, prevDcy);
                prevDcCb = WriteBlock(cb, (QuantIndex)1, prevDcCb);
                prevDcCr = WriteBlock(cr, (QuantIndex)1, prevDcCr);
            }
        }
    }

    /// <summary>
    /// 4:2:0 interleaved MCUs: 4 Y blocks + 1 Cb + 1 Cr per 16×16.
    /// One RGB→YCbCr pass per MCU (avoids converting each pixel twice via ToY + ToCbCr420).
    /// </summary>
    private void Encode420()
    {
        var y00 = new Block();
        var y10 = new Block();
        var y01 = new Block();
        var y11 = new Block();
        var cb = new Block();
        var cr = new Block();
        int prevDcy = 0,
            prevDcCb = 0,
            prevDcCr = 0;

        for (var y = 0; y < Image.Height; y += 16)
        {
            for (var x = 0; x < Image.Width; x += 16)
            {
                ToYCbCr420Mcu(x, y, y00, y10, y01, y11, cb, cr);
                prevDcy = WriteBlock(y00, 0, prevDcy);
                prevDcy = WriteBlock(y10, 0, prevDcy);
                prevDcy = WriteBlock(y01, 0, prevDcy);
                prevDcy = WriteBlock(y11, 0, prevDcy);
                prevDcCb = WriteBlock(cb, (QuantIndex)1, prevDcCb);
                prevDcCr = WriteBlock(cr, (QuantIndex)1, prevDcCr);
            }
        }
    }

    private static void StoreBlockClamped(ReadOnlySpan<int> block, byte[] dst, int offset, int stride)
    {
        // Scalar clamp: Lane-extract SIMD clamp was slower than Math.Clamp on this path.
        for (var y = 0; y < 8; y++)
        {
            var source = block.Slice(y * 8, 8);
            var target = dst.AsSpan(offset + y * stride, 8);
            for (var x = 0; x < 8; x++)
                target[x] = (byte)Math.Clamp(source[x] + 128, 0, 255);
        }
    }

    private void MakeImg(int mxx, int myy, StartOfFrame frame)
    {
        if (frame.TypeOfImage == ImageType.GreyScale)
        {
            var m = new GreyImage(8 * mxx, 8 * myy);
            Img1 = m.SubImage(0, 0, frame.Width, frame.Height);
        }
        else
        {
            var h0 = frame.Components[0].HorizontalSamplingFactor;
            var v0 = frame.Components[0].VerticalSamplingFactor;
            var hRatio = h0 / frame.Components[1].HorizontalSamplingFactor;
            var vRatio = v0 / frame.Components[1].VerticalSamplingFactor;

            var ratio = YCbCrSubsampleRatio.YCbCrSubsampleRatio444;
            switch ((hRatio << 4) | vRatio)
            {
                case 0x11:
                    ratio = YCbCrSubsampleRatio.YCbCrSubsampleRatio444;
                    break;

                case 0x12:
                    ratio = YCbCrSubsampleRatio.YCbCrSubsampleRatio440;
                    break;

                case 0x21:
                    ratio = YCbCrSubsampleRatio.YCbCrSubsampleRatio422;
                    break;

                case 0x22:
                    ratio = YCbCrSubsampleRatio.YCbCrSubsampleRatio420;
                    break;

                case 0x41:
                    ratio = YCbCrSubsampleRatio.YCbCrSubsampleRatio411;
                    break;

                case 0x42:
                    ratio = YCbCrSubsampleRatio.YCbCrSubsampleRatio410;
                    break;
            }

            var m = new YCbCrImage(8 * h0 * mxx, 8 * v0 * myy, ratio);
            _img3 = m.SubImage(0, 0, frame.Width, frame.Height);
        }
    }

    private void Refine(Block b, Huffman h, int zigStart, int zigEnd, int delta)
    {
        if (zigStart == 0)
        {
            if (zigEnd != 0)
                throw new Exception("Invalid state for zig DC component");

            var bit = Bytes.DecodeBit();
            if (bit)
                b[0] |= delta;

            return;
        }

        var zig = zigStart;
        if (_endOfBlockRun == 0)
        {
            for (; zig <= zigEnd; zig++)
            {
                var done = false;
                var z = 0;
                var val = h.DecodeHuffman(Bytes);
                var val0 = val >> 4;
                var val1 = val & 0x0f;

                switch (val1)
                {
                    case 0:
                        if (val0 != 0x0f)
                        {
                            _endOfBlockRun = (ushort)(1 << val0);
                            if (val0 != 0)
                            {
                                var bits = Bytes.DecodeBits(val0);
                                _endOfBlockRun |= (ushort)bits;
                            }

                            done = true;
                        }
                        break;

                    case 1:
                        z = delta;
                        var bit = Bytes.DecodeBit();
                        if (!bit)
                            z = -z;
                        break;

                    default:
                        throw new Exception("unexpected Huffman code");
                }

                if (done)
                    break;

                zig = RefineNonZeroes(b, zig, zigEnd, val0, delta);
                if (zig > zigEnd)
                    throw new Exception(
                        string.Format("too many coefficients {0} > {1}", zig, zigEnd)
                    );

                if (z != 0)
                    b[Unzig[zig]] = z;
            }
        }

        if (_endOfBlockRun > 0)
        {
            _endOfBlockRun--;
            RefineNonZeroes(b, zig, zigEnd, -1, delta);
        }
    }

    private int RefineNonZeroes(Block b, int zig, int zigEnd, int nz, int delta)
    {
        for (; zig <= zigEnd; zig++)
        {
            var u = Unzig[zig];
            if (b[u] == 0)
            {
                if (nz == 0)
                    break;
                nz--;
                continue;
            }

            var bit = Bytes.DecodeBit();
            if (!bit)
                continue;

            if (b[u] >= 0)
                b[u] += delta;
            else
                b[u] -= delta;
        }

        return zig;
    }

    private void ToYCbCr(int x, int y, Block yBlock, Block cbBlock, Block crBlock)
    {
        int xmax = Image.Width - 1;
        int ymax = Image.Height - 1;
        var pixels = Image.PixelSpan;
        int stride = Image.Stride;
        var yData = yBlock.Data.AsSpan(yBlock.Offset, Block.BlockSize);
        var cbData = cbBlock.Data.AsSpan(cbBlock.Offset, Block.BlockSize);
        var crData = crBlock.Data.AsSpan(crBlock.Offset, Block.BlockSize);

        for (int j = 0; j < 8; j++)
        {
            int row = y + j;
            if (row > ymax)
                row = ymax;
            int rowBase = row * stride;
            for (int i = 0; i < 8; i++)
            {
                int col = x + i;
                if (col > xmax)
                    col = xmax;
                var pixel = pixels[col + rowBase];
                int r = pixel.R;
                int g = pixel.G;
                int b = pixel.B;

                int index = 8 * j + i;
                yData[index] = (YR * r + YG * g + YB * b + 32768) >> 16;
                cbData[index] = 128 + ((CbR * r + CbG * g + CbB * b + 32768) >> 16);
                crData[index] = 128 + ((CrR * r + CrG * g + CrB * b + 32768) >> 16);
            }
        }
    }

    /// <summary>
    /// Fills four Y 8×8 blocks and Cb/Cr for one 16×16 MCU with a single RGB pass.
    /// Chroma: convert then 2×2 average (same as the former ToY + ToCbCr420 path).
    /// Block order: y00 (0,0), y10 (8,0), y01 (0,8), y11 (8,8).
    /// </summary>
    private void ToYCbCr420Mcu(
        int x,
        int y,
        Block y00,
        Block y10,
        Block y01,
        Block y11,
        Block cbBlock,
        Block crBlock
    )
    {
        int xmax = Image.Width - 1;
        int ymax = Image.Height - 1;
        var pixels = Image.PixelSpan;
        int stride = Image.Stride;
        var y00Data = y00.Data.AsSpan(y00.Offset, Block.BlockSize);
        var y10Data = y10.Data.AsSpan(y10.Offset, Block.BlockSize);
        var y01Data = y01.Data.AsSpan(y01.Offset, Block.BlockSize);
        var y11Data = y11.Data.AsSpan(y11.Offset, Block.BlockSize);
        var cbData = cbBlock.Data.AsSpan(cbBlock.Offset, Block.BlockSize);
        var crData = crBlock.Data.AsSpan(crBlock.Offset, Block.BlockSize);

        Span<int> cbSum = stackalloc int[64];
        Span<int> crSum = stackalloc int[64];
        cbSum.Clear();
        crSum.Clear();

        for (int j = 0; j < 16; j++)
        {
            int row = y + j;
            if (row > ymax)
                row = ymax;
            int rowBase = row * stride;
            int j8 = j & 7;
            bool bottom = j >= 8;
            for (int i = 0; i < 16; i++)
            {
                int col = x + i;
                if (col > xmax)
                    col = xmax;
                var pixel = pixels[col + rowBase];
                int r = pixel.R;
                int g = pixel.G;
                int b = pixel.B;

                int yy = (YR * r + YG * g + YB * b + 32768) >> 16;
                int cbv = 128 + ((CbR * r + CbG * g + CbB * b + 32768) >> 16);
                int crv = 128 + ((CrR * r + CrG * g + CrB * b + 32768) >> 16);

                int i8 = i & 7;
                int yIndex = 8 * j8 + i8;
                if (!bottom)
                {
                    if (i < 8)
                        y00Data[yIndex] = yy;
                    else
                        y10Data[yIndex] = yy;
                }
                else
                {
                    if (i < 8)
                        y01Data[yIndex] = yy;
                    else
                        y11Data[yIndex] = yy;
                }

                int ci = (j >> 1) * 8 + (i >> 1);
                cbSum[ci] += cbv;
                crSum[ci] += crv;
            }
        }

        for (int i = 0; i < 64; i++)
        {
            cbData[i] = (cbSum[i] + 2) >> 2;
            crData[i] = (crSum[i] + 2) >> 2;
        }
    }

    private int WriteBlock(Block b, QuantIndex q, int prevDc)
    {
        ForwardDiscreteCosineTransform.Transform(b);

        var quant = DefineQuantizationTableSegment.Quant[(int)q];
        // Emit the DC delta.
        var dc = Div(b[0], 8 * quant[0]);
        EmitHuffRle((HuffmanIndex)(2 * (int)q + 0), 0, dc - prevDc);

        // Emit the AC components.
        var h = (HuffmanIndex)(2 * (int)q + 1);
        var runLength = 0;

        for (var zig = 1; zig < Block.BlockSize; zig++)
        {
            var ac = Div(b[Unzig[zig]], 8 * quant[zig]);

            if (ac == 0)
            {
                runLength++;
            }
            else
            {
                while (runLength > 15)
                {
                    EmitHuff(h, 0xf0);
                    runLength -= 16;
                }

                EmitHuffRle(h, runLength, ac);
                runLength = 0;
            }
        }
        if (runLength > 0)
            EmitHuff(h, 0x00);
        return dc;
    }
}
