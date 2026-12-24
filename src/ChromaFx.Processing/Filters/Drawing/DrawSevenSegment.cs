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
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Drawing;

/// <summary>
/// Draws anti-aliased seven-segment text (LCD / LED / camera date-stamp style) at any size, with
/// optional italic skew and a screen-blended glow. Glyphs are drawn in code, so no font file or
/// licence is involved. Supports 0–9, A–F (b and d as lowercase forms), '-', '_', ' ', '\'', ':',
/// and '.'; other characters advance like a digit and draw nothing.
/// </summary>
public sealed class DrawSevenSegment : IFilter, IFilterInfo
{
    /// <summary>
    /// Creates a seven-segment text filter.
    /// </summary>
    /// <param name="text">Text to draw.</param>
    /// <param name="x">Left edge of the text box in pixels.</param>
    /// <param name="y">Top edge of the text box in pixels.</param>
    /// <param name="digitHeight">Digit height in pixels (≥ 4).</param>
    /// <param name="color">Segment color (alpha is honored).</param>
    /// <param name="skew">Italic slant as horizontal shift per unit height (0 = upright). Default 0.12.</param>
    /// <param name="glow">Glow intensity (0–1; 0 = none). Default 0.</param>
    public DrawSevenSegment(
        string text,
        int x,
        int y,
        int digitHeight,
        Color color,
        float skew = 0.12f,
        float glow = 0f
    )
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
        X = x;
        Y = y;
        DigitHeight = Math.Max(4, digitHeight);
        Color = color;
        Skew = Math.Clamp(skew, -0.5f, 0.5f);
        Glow = Math.Clamp(glow, 0f, 1f);
    }

    /// <summary>Gets the text.</summary>
    public string Text { get; }

    /// <summary>Gets the left edge of the text box.</summary>
    public int X { get; }

    /// <summary>Gets the top edge of the text box.</summary>
    public int Y { get; }

    /// <summary>Gets the digit height in pixels.</summary>
    public int DigitHeight { get; }

    /// <summary>Gets the segment color.</summary>
    public Color Color { get; }

    /// <summary>Gets the italic skew.</summary>
    public float Skew { get; }

    /// <summary>Gets the glow intensity.</summary>
    public float Glow { get; }

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <summary>
    /// Measures the text box (width × <paramref name="digitHeight"/>) that <see cref="DrawSevenSegment"/>
    /// fills, so callers can anchor text to a corner. Glow may extend beyond it.
    /// </summary>
    public static (int Width, int Height) Measure(string text, int digitHeight, float skew = 0.12f)
    {
        ArgumentNullException.ThrowIfNull(text);
        var h = Math.Max(4, digitHeight);
        var width = SevenSegmentRenderer.MeasureWidth(text, h, Math.Clamp(skew, -0.5f, 0.5f));
        return ((int)MathF.Ceiling(width), text.Length == 0 ? 0 : h);
    }

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || Text.Length == 0 || Color.A == 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        float h = DigitHeight;
        var glowRadius = Glow > 0f ? Math.Max(2, (int)(h * 0.18f)) : 0;
        var pad = glowRadius * 2 + 1;
        var (textW, _) = Measure(Text, DigitHeight, Skew);
        var mask = new CoverageMask(textW + 2 * pad, DigitHeight + 2 * pad);

        var pen = (float)pad;
        foreach (var ch in Text)
        {
            SevenSegmentRenderer.DrawGlyph(mask, ch, pen, pad, h, Skew);
            pen += SevenSegmentRenderer.Advance(ch, h);
        }

        var core = mask.Data;
        var glow = glowRadius > 0 ? mask.Blurred(glowRadius, 2) : null;
        var alpha = Color.A / 255f;
        var glowStrength = Glow * 1.5f * alpha;
        var left = X - pad;
        var top = Y - pad;

        for (var my = 0; my < mask.Height; my++)
        {
            var y = top + my;
            if (y < targetLocation.MinY || y >= targetLocation.MaxY)
                continue;
            var row = image.GetRowSpan(y);
            for (var mx = 0; mx < mask.Width; mx++)
            {
                var x = left + mx;
                if (x < targetLocation.Left || x >= targetLocation.Right)
                    continue;
                var i = my * mask.Width + mx;
                var a = core[i] * alpha;
                var gl = glow is null ? 0f : glow[i] * glowStrength;
                if (a <= 0f && gl <= 0f)
                    continue;

                var c = row[x];
                var r = c.R + (Color.R - c.R) * a;
                var g = c.G + (Color.G - c.G) * a;
                var b = c.B + (Color.B - c.B) * a;
                if (gl > 0f)
                {
                    r = Screen(r, Color.R / 255f * gl);
                    g = Screen(g, Color.G / 255f * gl);
                    b = Screen(b, Color.B / 255f * gl);
                }

                var outA = c.A + (255 - c.A) * Math.Min(1f, a + gl);
                row[x] = new Color(ToByte(r), ToByte(g), ToByte(b), ToByte(outA));
            }
        }

        return image;
    }

    private static float Screen(float b, float light) => 255f - (255f - b) * (1f - Math.Clamp(light, 0f, 1f));

    private static byte ToByte(float v) => (byte)Math.Clamp((int)(v + 0.5f), 0, 255);
}
