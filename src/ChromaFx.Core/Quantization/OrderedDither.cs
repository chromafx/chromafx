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

namespace ChromaFx.Core.Quantization;

/// <summary>
/// Shared Bayer matrices and channel bias for ordered dither.
/// Callers choose scale / rounding so Quantize (~±32 at strength 1)
/// and Retro (~±127.5 at strength 1) stay bit-identical to their prior formulas.
/// </summary>
internal static class OrderedDither
{
    /// <summary>
    /// Scale for Processing <c>Quantize</c> ordered dither:
    /// <c>(t − 0.5) × strength × 64</c> (equivalent to the old ±32 × 2 formula).
    /// </summary>
    public const float QuantizeBiasScale = 64f;

    /// <summary>
    /// Scale for Retro palette dither: <c>round((t − 0.5) × strength × 255)</c>.
    /// </summary>
    public const float RetroBiasScale = 255f;

    private static readonly byte[] Bayer2 = [0, 2, 3, 1];

    private static readonly byte[] Bayer4 =
    [
        0, 8, 2, 10,
        12, 4, 14, 6,
        3, 11, 1, 9,
        15, 7, 13, 5,
    ];

    private static readonly byte[] Bayer8 =
    [
        0, 32, 8, 40, 2, 34, 10, 42,
        48, 16, 56, 24, 50, 18, 58, 26,
        12, 44, 4, 36, 14, 46, 6, 38,
        60, 28, 52, 20, 62, 30, 54, 22,
        3, 35, 11, 43, 1, 33, 9, 41,
        51, 19, 59, 27, 49, 17, 57, 25,
        15, 47, 7, 39, 13, 45, 5, 37,
        63, 31, 55, 23, 61, 29, 53, 21,
    ];

    // 16x16 void-and-cluster blue-noise rank matrix (values 0..255).
    private static readonly byte[] BlueNoise16 =
    [
        131, 187, 8, 78, 50, 18, 134, 89, 155, 102, 29, 95, 184, 73, 22, 86,
        228, 40, 244, 169, 217, 111, 251, 42, 196, 15, 232, 128, 53, 240, 160, 114,
        98, 145, 63, 117, 27, 182, 70, 149, 82, 213, 67, 172, 19, 105, 188, 35,
        177, 13, 204, 153, 238, 92, 126, 5, 247, 119, 34, 224, 143, 206, 61, 252,
        56, 221, 85, 37, 166, 47, 199, 174, 108, 162, 190, 80, 12, 179, 93, 136,
        139, 104, 192, 122, 6, 242, 14, 230, 59, 23, 250, 44, 235, 68, 215, 25,
        248, 21, 158, 72, 210, 133, 99, 151, 185, 138, 101, 168, 124, 156, 4, 194,
        75, 181, 48, 234, 17, 171, 62, 220, 31, 77, 211, 9, 201, 51, 226, 110,
        164, 112, 200, 90, 146, 84, 246, 115, 165, 239, 129, 180, 91, 142, 74, 175,
        30, 253, 39, 125, 223, 3, 193, 45, 20, 150, 55, 243, 33, 219, 16, 237,
        214, 65, 170, 10, 178, 137, 103, 161, 229, 87, 197, 106, 163, 118, 186, 60,
        96, 148, 81, 241, 54, 208, 28, 254, 69, 132, 11, 225, 46, 79, 249, 127,
        191, 24, 218, 116, 159, 71, 189, 94, 144, 41, 176, 140, 205, 1, 152, 36,
        52, 135, 100, 38, 231, 15, 123, 212, 2, 236, 109, 64, 97, 227, 83, 198,
        233, 76, 183, 167, 88, 202, 49, 157, 120, 195, 26, 245, 173, 43, 130, 66,
        7, 207, 29, 141, 58, 113, 255, 32, 222, 70, 154, 84, 18, 209, 111, 147,
    ];

    /// <summary>
    /// Returns the power-of-two side length of the ordered dither matrix (2, 4, 8, or 16).
    /// </summary>
    public static int GetMatrixSide(OrderedDitherMethod method) =>
        method switch
        {
            OrderedDitherMethod.Bayer2x2 => 2,
            OrderedDitherMethod.Bayer4x4 => 4,
            OrderedDitherMethod.Bayer8x8 => 8,
            OrderedDitherMethod.BlueNoise => 16,
            _ => 4,
        };

    /// <summary>
    /// Threshold in (0, 1) for the cell at (<paramref name="x"/>, <paramref name="y"/>).
    /// Returns 0.5 when <paramref name="method"/> is <see cref="OrderedDitherMethod.None"/>.
    /// </summary>
    public static float Threshold(int x, int y, OrderedDitherMethod method)
    {
        if (method == OrderedDitherMethod.Bayer2x2)
        {
            var cell = Bayer2[(y & 1) * 2 + (x & 1)];
            return (cell + 0.5f) / 4f;
        }

        if (method == OrderedDitherMethod.Bayer4x4)
        {
            var cell = Bayer4[(y & 3) * 4 + (x & 3)];
            return (cell + 0.5f) / 16f;
        }

        if (method == OrderedDitherMethod.Bayer8x8)
        {
            var cell = Bayer8[(y & 7) * 8 + (x & 7)];
            return (cell + 0.5f) / 64f;
        }

        if (method == OrderedDitherMethod.BlueNoise)
        {
            var cell = BlueNoise16[(y & 15) * 16 + (x & 15)];
            return (cell + 0.5f) / 256f;
        }

        return 0.5f;
    }

    /// <summary>
    /// Integer channel bias: <c>(t − 0.5) × strength × scale</c>, optionally rounded.
    /// </summary>
    public static int ChannelBias(
        int x,
        int y,
        OrderedDitherMethod method,
        float strength,
        float scale,
        bool round = false
    )
    {
        if (method == OrderedDitherMethod.None || strength == 0f)
            return 0;

        var v = (Threshold(x, y, method) - 0.5f) * strength * scale;
        return round ? (int)MathF.Round(v) : (int)v;
    }

    /// <summary>
    /// Biases a channel and clamps to 0–255.
    /// </summary>
    public static byte BiasChannel(
        byte value,
        int x,
        int y,
        OrderedDitherMethod method,
        float strength,
        float scale,
        bool round = false
    )
    {
        var bias = ChannelBias(x, y, method, strength, scale, round);
        if (bias == 0)
            return value;
        return (byte)Math.Clamp(value + bias, 0, 255);
    }

    /// <summary>
    /// Precomputes per-cell biases for a Bayer matrix (length 16 or 64). Empty when method is None.
    /// Index as <c>(y &amp; mask) * side + (x &amp; mask)</c> with <c>side</c> 4 or 8.
    /// </summary>
    public static int[] BuildBiasTable(
        OrderedDitherMethod method,
        float strength,
        float scale,
        bool round = false
    )
    {
        if (method == OrderedDitherMethod.None || strength == 0f)
            return [];

        var side = GetMatrixSide(method);
        var table = new int[side * side];
        for (var y = 0; y < side; y++)
        {
            for (var x = 0; x < side; x++)
                table[y * side + x] = ChannelBias(x, y, method, strength, scale, round);
        }

        return table;
    }
}
