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
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Convolution;

/// <summary>
/// Box blur (separable two-pass implementation).
/// </summary>
/// <seealso cref="ConvolutionBase" />
public class BoxBlur : ConvolutionBase
{
    /// <summary>
    /// Separable path ignores <see cref="Matrix"/>; cap keeps Combine/Matrix callers safe.
    /// </summary>
    public const int MaxSize = 1024;

    /// <summary>
    /// Initializes a new instance of the <see cref="BoxBlur"/> class.
    /// </summary>
    /// <param name="size">The size.</param>
    public BoxBlur(int size)
    {
        size = Math.Clamp(size, 1, MaxSize);
        Height = size;
        Width = size;
    }

    /// <inheritdoc />
    public override bool Absolute => false;

    /// <inheritdoc />
    public override int Height { get; }

    /// <inheritdoc />
    public override float[] Matrix
    {
        get
        {
            if (_matrix is null)
            {
                _matrix = new float[Width * Height];
                Array.Fill(_matrix, 1f);
            }

            return _matrix;
        }
    }

    /// <inheritdoc />
    public override float Offset => 0;

    /// <inheritdoc />
    public override int Width { get; }

    private float[] _matrix;

    /// <inheritdoc />
    public override Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        var size = Width;
        if (size <= 1)
            return image;

        var radius = size >> 1;
        var width = image.Width;
        var height = image.Height;
        var stride = image.Stride;
        // Temp uses the same stride layout so vertical indexing matches.
        var temp = FilterBufferPool.RentCopy(image.PixelSpan);
        try
        {
            // Horizontal pass: source → temp (full image so vertical edges stay consistent).
            FilterParallelism.ForRows(
                new Rectangle(0, 0, width, height),
                y =>
                {
                    BlurRowHorizontal(image.GetRowSpan(y), temp.AsSpan(y * stride, width), radius);
                }
            );

            // Vertical pass: temp → source (sliding window per column; target X range).
            var top = targetLocation.MinY;
            var bottom = targetLocation.MaxY;
            var left = targetLocation.Left;
            var right = targetLocation.Right;
            FilterParallelism.For(
                left,
                right,
                (right - left) * (bottom - top),
                x => BlurColumnVertical(temp, image, x, top, bottom, radius, height, stride)
            );
        }
        finally
        {
            FilterBufferPool.Return(temp);
        }

        return image;
    }

    /// <summary>
    /// Sliding-window horizontal box blur for one row (alpha preserved).
    /// </summary>
    private static void BlurRowHorizontal(ReadOnlySpan<Color> src, Span<Color> dst, int radius)
    {
        var width = src.Length;
        if (width == 0)
            return;

        int sumR = 0,
            sumG = 0,
            sumB = 0,
            count = 0;

        // Seed window for x = 0: [0, min(radius, width-1)]
        var x1 = Math.Min(width - 1, radius);
        for (var xi = 0; xi <= x1; ++xi)
        {
            var p = src[xi];
            sumR += p.R;
            sumG += p.G;
            sumB += p.B;
            ++count;
        }

        for (var x = 0; x < width; ++x)
        {
            dst[x].R = (byte)(sumR / count);
            dst[x].G = (byte)(sumG / count);
            dst[x].B = (byte)(sumB / count);
            dst[x].A = src[x].A;

            // Advance window to center x+1: remove (x - radius), add (x + 1 + radius)
            var remove = x - radius;
            if (remove >= 0)
            {
                var p = src[remove];
                sumR -= p.R;
                sumG -= p.G;
                sumB -= p.B;
                --count;
            }

            var add = x + 1 + radius;
            if (add < width)
            {
                var p = src[add];
                sumR += p.R;
                sumG += p.G;
                sumB += p.B;
                ++count;
            }
        }
    }

    /// <summary>
    /// Sliding-window vertical box blur for one column (alpha preserved from temp).
    /// </summary>
    private static void BlurColumnVertical(
        Color[] temp,
        Image image,
        int x,
        int top,
        int bottom,
        int radius,
        int height,
        int stride
    )
    {
        if (top >= bottom)
            return;

        int sumR = 0,
            sumG = 0,
            sumB = 0,
            count = 0;

        // Seed window for y = top using the same clamp rules as the previous O(r) sum:
        // for center y, window is [max(0,y-radius), min(height-1,y+radius)].
        // At y=top, seed [max(0, top-radius), min(height-1, top+radius)].
        var y0 = Math.Max(0, top - radius);
        var y1 = Math.Min(height - 1, top + radius);
        for (var yi = y0; yi <= y1; ++yi)
        {
            var p = temp[yi * stride + x];
            sumR += p.R;
            sumG += p.G;
            sumB += p.B;
            ++count;
        }

        for (var y = top; y < bottom; ++y)
        {
            ref var outPx = ref image.GetRowSpan(y)[x];
            outPx.R = (byte)(sumR / count);
            outPx.G = (byte)(sumG / count);
            outPx.B = (byte)(sumB / count);
            outPx.A = temp[y * stride + x].A;

            // Advance window to center y+1
            var remove = y - radius;
            if (remove >= 0)
            {
                var p = temp[remove * stride + x];
                sumR -= p.R;
                sumG -= p.G;
                sumB -= p.B;
                --count;
            }

            var add = y + 1 + radius;
            if (add < height)
            {
                var p = temp[add * stride + x];
                sumR += p.R;
                sumG += p.G;
                sumB += p.B;
                ++count;
            }
        }
    }
}
