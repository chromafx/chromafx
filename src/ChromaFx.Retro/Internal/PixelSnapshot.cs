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

using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing;

namespace ChromaFx.Retro.Filters;

/// <summary>
/// Pooled tight pixel copy for Retro filters that sample a pre-mutate snapshot.
/// </summary>
internal readonly struct PixelSnapshot : IDisposable
{
    private readonly Color[] _pixels;

    public PixelSnapshot(Image image)
    {
        Width = image.Width;
        Height = image.Height;
        _pixels = FilterBufferPool.RentTightCopy(image);
    }

    public int Width { get; }
    public int Height { get; }

    public Color this[int x, int y] => _pixels[y * Width + x];

    public Span<Color> Row(int y) => _pixels.AsSpan(y * Width, Width);

    public Color SampleNearest(float fx, float fy)
    {
        var x = Math.Clamp((int)MathF.Round(fx), 0, Width - 1);
        var y = Math.Clamp((int)MathF.Round(fy), 0, Height - 1);
        return this[x, y];
    }

    public Color SampleFloor(float fx, float fy)
    {
        var x = Math.Clamp((int)MathF.Floor(fx), 0, Width - 1);
        var y = Math.Clamp((int)MathF.Floor(fy), 0, Height - 1);
        return this[x, y];
    }

    public Color SampleBilinear(float fx, float fy)
    {
        var w = Width;
        var h = Height;
        if (fx < 0f || fy < 0f || fx > w - 1 || fy > h - 1)
            return SampleNearest(fx, fy);

        var x0 = (int)MathF.Floor(fx);
        var y0 = (int)MathF.Floor(fy);
        var x1 = Math.Min(x0 + 1, w - 1);
        var y1 = Math.Min(y0 + 1, h - 1);
        var tx = fx - x0;
        var ty = fy - y0;
        var c00 = this[x0, y0];
        var c10 = this[x1, y0];
        var c01 = this[x0, y1];
        var c11 = this[x1, y1];
        return new Color(
            Bilerp(c00.Red, c10.Red, c01.Red, c11.Red, tx, ty),
            Bilerp(c00.Green, c10.Green, c01.Green, c11.Green, tx, ty),
            Bilerp(c00.Blue, c10.Blue, c01.Blue, c11.Blue, tx, ty),
            Bilerp(c00.Alpha, c10.Alpha, c01.Alpha, c11.Alpha, tx, ty)
        );
    }

    private static byte Bilerp(byte a, byte b, byte c, byte d, float tx, float ty)
    {
        var top = a + (b - a) * tx;
        var bot = c + (d - c) * tx;
        return (byte)(top + (bot - top) * ty + 0.5f);
    }

    public void Dispose() => FilterBufferPool.Return(_pixels);
}
