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
using ChromaFx.Processing.Filters;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Retro.Filters;

/// <summary>
/// Horizontal CRT-style scanlines: darkens RGB on a repeating vertical period.
/// Alpha is preserved. Stylized — not a CRT / NTSC model.
/// </summary>
/// <param name="strength">
/// How strongly dark bands attenuate RGB (0–1). Default 0.55.
/// </param>
/// <param name="spacing">
/// Period in rows between bright peaks (clamped to ≥ 1). Default 2.
/// </param>
public sealed class Scanlines(float strength = 0.55f, int spacing = 2) : IFilter
{
    /// <summary>
    /// Gets the dark-band attenuation strength (0–1).
    /// </summary>
    public float Strength { get; } = strength;

    /// <summary>
    /// Gets the scanline period in rows.
    /// </summary>
    public int Spacing { get; } = spacing;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return image;

        var amount = Math.Clamp(Strength, 0f, 1f);
        if (amount <= 0f)
            return image;

        var period = Math.Max(1, Spacing);
        targetLocation = targetLocation.Normalize(image);
        var invPeriod = MathF.PI * 2f / period;

        Parallel.For(
            targetLocation.MinY,
            targetLocation.MaxY,
            y =>
            {
                // Cosine troughs between bright peaks: y≡0 mod period stays bright.
                var wave = 0.5f - 0.5f * MathF.Cos(y * invPeriod);
                var mul = 1f - amount * wave;
                if (mul >= 0.999f)
                    return;

                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    ref var p = ref row[x];
                    p = new Color(
                        (byte)(p.R * mul + 0.5f),
                        (byte)(p.G * mul + 0.5f),
                        (byte)(p.B * mul + 0.5f),
                        p.A
                    );
                }
            }
        );

        return image;
    }
}
