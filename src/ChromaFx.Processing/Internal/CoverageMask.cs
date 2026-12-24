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

namespace ChromaFx.Processing;

/// <summary>
/// Row-major float coverage buffer (0–1) used to rasterize procedural shapes before compositing.
/// </summary>
internal sealed class CoverageMask(int width, int height)
{
    public int Width { get; } = width;

    public int Height { get; } = height;

    public float[] Data { get; } = new float[checked(width * height)];

    /// <summary>
    /// Adds the area coverage of an axis-aligned rectangle, sheared horizontally by
    /// <paramref name="skew"/> around <paramref name="baseline"/> (italic slant; 0 = upright).
    /// </summary>
    public void FillRect(float x0, float y0, float x1, float y1, float skew = 0f, float baseline = 0f)
    {
        var yStart = Math.Max(0, (int)MathF.Floor(y0));
        var yEnd = Math.Min(Height, (int)MathF.Ceiling(y1));
        for (var y = yStart; y < yEnd; y++)
        {
            var coverY = Math.Min(y + 1f, y1) - Math.Max(y, y0);
            if (coverY <= 0f)
                continue;
            var shift = skew * (baseline - (y + 0.5f));
            var sx0 = x0 + shift;
            var sx1 = x1 + shift;
            var xStart = Math.Max(0, (int)MathF.Floor(sx0));
            var xEnd = Math.Min(Width, (int)MathF.Ceiling(sx1));
            var row = y * Width;
            for (var x = xStart; x < xEnd; x++)
            {
                var coverX = Math.Min(x + 1f, sx1) - Math.Max(x, sx0);
                if (coverX <= 0f)
                    continue;
                ref var m = ref Data[row + x];
                m = Math.Min(1f, m + coverY * coverX);
            }
        }
    }

    /// <summary>Returns a blurred copy (separable sliding box, applied <paramref name="passes"/> times).</summary>
    public float[] Blurred(int radius, int passes)
    {
        var src = (float[])Data.Clone();
        if (radius <= 0 || passes <= 0)
            return src;

        var tmp = new float[src.Length];
        var norm = 1f / (2 * radius + 1);
        for (var p = 0; p < passes; p++)
        {
            for (var y = 0; y < Height; y++)
            {
                var row = y * Width;
                var sum = 0f;
                for (var k = -radius; k <= radius; k++)
                    sum += src[row + Math.Clamp(k, 0, Width - 1)];
                for (var x = 0; x < Width; x++)
                {
                    tmp[row + x] = sum * norm;
                    sum += src[row + Math.Min(x + radius + 1, Width - 1)] - src[row + Math.Max(x - radius, 0)];
                }
            }

            for (var x = 0; x < Width; x++)
            {
                var sum = 0f;
                for (var k = -radius; k <= radius; k++)
                    sum += tmp[Math.Clamp(k, 0, Height - 1) * Width + x];
                for (var y = 0; y < Height; y++)
                {
                    src[y * Width + x] = sum * norm;
                    sum +=
                        tmp[Math.Min(y + radius + 1, Height - 1) * Width + x]
                        - tmp[Math.Max(y - radius, 0) * Width + x];
                }
            }
        }

        return src;
    }
}
