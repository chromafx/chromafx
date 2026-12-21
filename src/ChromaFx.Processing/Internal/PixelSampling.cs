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

using ChromaFx.Core.Colors;

namespace ChromaFx.Processing;

/// <summary>
/// Sampling helpers over a tight row-major <see cref="Color"/> buffer.
/// Bilinear math matches Retro <c>PixelSnapshot.SampleBilinear</c> so shared warps stay bit-identical.
/// </summary>
internal static class PixelSampling
{
    public static Color Nearest(Color[] pixels, int width, int height, float fx, float fy)
    {
        var x = Math.Clamp((int)MathF.Round(fx), 0, width - 1);
        var y = Math.Clamp((int)MathF.Round(fy), 0, height - 1);
        return pixels[y * width + x];
    }

    public static Color Bilinear(Color[] pixels, int width, int height, float fx, float fy)
    {
        if (fx < 0f || fy < 0f || fx > width - 1 || fy > height - 1)
            return Nearest(pixels, width, height, fx, fy);

        var x0 = (int)MathF.Floor(fx);
        var y0 = (int)MathF.Floor(fy);
        var x1 = Math.Min(x0 + 1, width - 1);
        var y1 = Math.Min(y0 + 1, height - 1);
        var tx = fx - x0;
        var ty = fy - y0;
        var c00 = pixels[y0 * width + x0];
        var c10 = pixels[y0 * width + x1];
        var c01 = pixels[y1 * width + x0];
        var c11 = pixels[y1 * width + x1];
        return new Color(
            Bilerp(c00.R, c10.R, c01.R, c11.R, tx, ty),
            Bilerp(c00.G, c10.G, c01.G, c11.G, tx, ty),
            Bilerp(c00.B, c10.B, c01.B, c11.B, tx, ty),
            Bilerp(c00.A, c10.A, c01.A, c11.A, tx, ty)
        );
    }

    private static byte Bilerp(byte a, byte b, byte c, byte d, float tx, float ty)
    {
        var top = a + (b - a) * tx;
        var bot = c + (d - c) * tx;
        return (byte)(top + (bot - top) * ty + 0.5f);
    }
}
