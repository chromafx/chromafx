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

using System.Buffers;
using ChromaFx.Core;
using ChromaFx.Core.Colors;

namespace ChromaFx.Processing.Filters.Drawing;

/// <summary>
/// 4-connected flood fill from a seed pixel (exact color match). Paint uses alpha compositing.
/// </summary>
/// <seealso cref="ShapeFilterBase"/>
/// <param name="color">Fill color (honors alpha via compositing).</param>
/// <param name="x">Seed X.</param>
/// <param name="y">Seed Y.</param>
public class FloodFill(Color color, int x, int y) : ShapeFilterBase(color)
{
    /// <summary>
    /// Gets or sets the seed X coordinate.
    /// </summary>
    public int X { get; set; } = x;

    /// <summary>
    /// Gets or sets the seed Y coordinate.
    /// </summary>
    public int Y { get; set; } = y;

    /// <inheritdoc />
    public override Image Apply(Image image, Numerics.Rectangle targetLocation = default)
    {
        targetLocation =
            targetLocation == default
                ? new Numerics.Rectangle(0, 0, image.Width, image.Height)
                : targetLocation.Clamp(image);

        if (!targetLocation.Contains(X, Y))
            return image;

        var target = image.GetRowSpan(Y)[X];
        if (target == Color)
            return image;

        var width = image.Width;
        var height = image.Height;
        var bitLen = (width * height + 7) >> 3;
        var visited = ArrayPool<byte>.Shared.Rent(bitLen);
        Array.Clear(visited, 0, bitLen);
        var queue = new Queue<long>();
        try
        {
            Mark(visited, width, X, Y);
            queue.Enqueue(Pack(X, Y));
            Plot(image, X, Y, 1f, targetLocation);

            while (queue.Count > 0)
            {
                Unpack(queue.Dequeue(), out var cx, out var cy);
                TryEnqueue(image, targetLocation, target, visited, queue, width, height, cx - 1, cy);
                TryEnqueue(image, targetLocation, target, visited, queue, width, height, cx + 1, cy);
                TryEnqueue(image, targetLocation, target, visited, queue, width, height, cx, cy - 1);
                TryEnqueue(image, targetLocation, target, visited, queue, width, height, cx, cy + 1);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(visited);
        }

        return image;
    }

    private void TryEnqueue(
        Image image,
        Numerics.Rectangle targetLocation,
        Color target,
        byte[] visited,
        Queue<long> queue,
        int width,
        int height,
        int x,
        int y
    )
    {
        if ((uint)x >= (uint)width || (uint)y >= (uint)height)
            return;
        if (!targetLocation.Contains(x, y))
            return;
        if (IsMarked(visited, width, x, y))
            return;
        if (image.GetRowSpan(y)[x] != target)
            return;
        Mark(visited, width, x, y);
        Plot(image, x, y, 1f, targetLocation);
        queue.Enqueue(Pack(x, y));
    }

    private static long Pack(int x, int y) => ((long)y << 32) | (uint)x;

    private static void Unpack(long packed, out int x, out int y)
    {
        x = (int)packed;
        y = (int)(packed >>> 32);
    }

    private static bool IsMarked(byte[] visited, int width, int x, int y)
    {
        var i = y * width + x;
        return (visited[i >> 3] & (1 << (i & 7))) != 0;
    }

    private static void Mark(byte[] visited, int width, int x, int y)
    {
        var i = y * width + x;
        visited[i >> 3] |= (byte)(1 << (i & 7));
    }
}
