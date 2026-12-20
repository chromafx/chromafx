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

namespace ChromaFx.Core.Quantization;

/// <summary>
/// Shared palette helpers (nearest RGB).
/// </summary>
internal static class Palette
{
    /// <summary>
    /// Returns the palette entry with the smallest squared RGB distance to (<paramref name="r"/>,<paramref name="g"/>,<paramref name="b"/>).
    /// </summary>
    public static Color NearestRgb(IReadOnlyList<Color> palette, byte r, byte g, byte b) =>
        NearestRgb(palette, (int)r, g, b);

    /// <summary>
    /// Returns the palette entry with the smallest squared RGB distance to (<paramref name="r"/>,<paramref name="g"/>,<paramref name="b"/>).
    /// Channel values may be outside 0–255 (e.g. after dither bias before clamp).
    /// </summary>
    public static Color NearestRgb(IReadOnlyList<Color> palette, int r, int g, int b)
    {
        var best = 0;
        var bestDist = int.MaxValue;
        for (var i = 0; i < palette.Count; i++)
        {
            var c = palette[i];
            var dr = r - c.R;
            var dg = g - c.G;
            var db = b - c.B;
            var d = dr * dr + dg * dg + db * db;
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }

        return palette[best];
    }

    /// <summary>
    /// Precomputes CIELAB coordinates for each palette entry.
    /// </summary>
    public static (float L, float A, float B)[] ToLab(IReadOnlyList<Color> palette)
    {
        var result = new (float L, float A, float B)[palette.Count];
        for (var i = 0; i < palette.Count; i++)
        {
            ColorDifference.ToLab(palette[i], out var l, out var a, out var b);
            result[i] = ((float)l, (float)a, (float)b);
        }

        return result;
    }

    /// <summary>
    /// Returns the palette entry with the smallest squared CIELAB distance to (<paramref name="r"/>,<paramref name="g"/>,<paramref name="b"/>).
    /// </summary>
    public static Color NearestLab(
        IReadOnlyList<Color> palette,
        (float L, float A, float B)[] labPalette,
        byte r,
        byte g,
        byte b
    )
    {
        ColorDifference.ToLab(new Color(r, g, b, 255), out var l, out var a, out var bl);
        var fl = (float)l;
        var fa = (float)a;
        var fb = (float)bl;

        var best = 0;
        var bestDist = float.MaxValue;
        for (var i = 0; i < labPalette.Length; i++)
        {
            var entry = labPalette[i];
            var dl = fl - entry.L;
            var da = fa - entry.A;
            var db = fb - entry.B;
            var d = dl * dl + da * da + db * db;
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }

        return palette[best];
    }
}
