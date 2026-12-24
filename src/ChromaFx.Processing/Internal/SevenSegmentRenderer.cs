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
/// Rasterizes seven-segment glyphs (drawn in code; no font data) into a <see cref="CoverageMask"/>.
/// Supports 0–9, A–F (b and d lowercase forms), '-', '_', ' ', '\'', ':', and '.'.
/// </summary>
internal static class SevenSegmentRenderer
{
    // Segment bits a b c d e f g = top, top-right, bottom-right, bottom, bottom-left, top-left, middle.
    private static readonly byte[] Digits =
    [
        0b1111110, 0b0110000, 0b1101101, 0b1111001, 0b0110011,
        0b1011011, 0b1011111, 0b1110000, 0b1111111, 0b1111011,
    ];

    private static readonly byte[] HexLetters =
    [
        0b1110111, 0b0011111, 0b1001110, 0b0111101, 0b1001111, 0b1000111,
    ];

    public static float DigitWidth(float height) => height * 0.55f;

    public static float Stroke(float height) => height * 0.13f;

    public static float Gap(float height) => height * 0.22f;

    public static bool IsSupported(char ch) =>
        ch is (>= '0' and <= '9') or (>= 'A' and <= 'F') or (>= 'a' and <= 'f') or '-' or '_' or ' ' or '\'' or ':' or '.';

    /// <summary>Horizontal advance of <paramref name="ch"/> including the trailing gap.</summary>
    public static float Advance(char ch, float height) =>
        ch switch
        {
            ' ' => DigitWidth(height) * 0.6f,
            '\'' or ':' or '.' => Stroke(height) + Gap(height),
            _ => DigitWidth(height) + Gap(height),
        };

    /// <summary>Unpadded width of <paramref name="text"/> including the skew overhang.</summary>
    public static float MeasureWidth(string text, float height, float skew)
    {
        if (text.Length == 0)
            return 0f;
        var width = 0f;
        foreach (var ch in text)
            width += Advance(ch, height);
        return width - Gap(height) + MathF.Abs(skew) * height;
    }

    /// <summary>
    /// Draws one glyph with its box top-left at (<paramref name="ox"/>, <paramref name="oy"/>).
    /// Skew shears around the glyph baseline (bottom edge).
    /// </summary>
    public static void DrawGlyph(CoverageMask mask, char ch, float ox, float oy, float height, float skew)
    {
        var w = DigitWidth(height);
        var t = Stroke(height);
        var baseline = oy + height;
        // Negative skew leans left; shift right so the glyph stays inside its box.
        if (skew < 0f)
            ox += -skew * height;

        switch (ch)
        {
            case '\'':
                mask.FillRect(ox, oy, ox + t, oy + height * 0.32f, skew, baseline);
                return;
            case '.':
                mask.FillRect(ox, oy + height - t, ox + t, oy + height, skew, baseline);
                return;
            case ':':
                mask.FillRect(ox, oy + height * 0.25f, ox + t, oy + height * 0.25f + t, skew, baseline);
                mask.FillRect(ox, oy + height * 0.75f - t, ox + t, oy + height * 0.75f, skew, baseline);
                return;
        }

        int bits;
        if (ch is >= '0' and <= '9')
            bits = Digits[ch - '0'];
        else if (ch is >= 'A' and <= 'F')
            bits = HexLetters[ch - 'A'];
        else if (ch is >= 'a' and <= 'f')
            bits = HexLetters[ch - 'a'];
        else if (ch == '-')
            bits = 0b0000001;
        else if (ch == '_')
            bits = 0b0001000;
        else
            return;

        var mid = oy + height / 2f;
        var inset = t * 0.18f;
        Span<(float X0, float Y0, float X1, float Y1)> segments =
        [
            (ox + t, oy, ox + w - t, oy + t),
            (ox + w - t, oy + t, ox + w, mid - t / 2),
            (ox + w - t, mid + t / 2, ox + w, oy + height - t),
            (ox + t, oy + height - t, ox + w - t, oy + height),
            (ox, mid + t / 2, ox + t, oy + height - t),
            (ox, oy + t, ox + t, mid - t / 2),
            (ox + t, mid - t / 2, ox + w - t, mid + t / 2),
        ];
        for (var i = 0; i < 7; i++)
        {
            if ((bits & (1 << (6 - i))) == 0)
                continue;
            var (x0, y0, x1, y1) = segments[i];
            if (x1 - x0 > y1 - y0)
                mask.FillRect(x0 + inset, y0, x1 - inset, y1, skew, baseline);
            else
                mask.FillRect(x0, y0 + inset, x1, y1 - inset, skew, baseline);
        }
    }
}
