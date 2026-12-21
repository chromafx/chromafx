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

namespace ChromaFx.Processing.Filters.Effects;

/// <summary>
/// A color stop in a <see cref="ColorGradient"/>.
/// </summary>
/// <param name="Position">Position along the gradient (0–1; clamped).</param>
/// <param name="Color">Color at this position (alpha is interpolated too).</param>
public readonly record struct GradientStop(float Position, Color Color);

/// <summary>
/// Piecewise-linear multi-stop color gradient used by <see cref="LinearGradient"/>,
/// <see cref="RadialGradient"/>, and <see cref="GradientMap"/>.
/// </summary>
public sealed class ColorGradient
{
    private readonly GradientStop[] _stops;

    /// <summary>
    /// Creates a gradient from one or more stops (sorted by position; positions clamped to 0–1).
    /// </summary>
    public ColorGradient(params GradientStop[] stops)
    {
        ArgumentNullException.ThrowIfNull(stops);
        if (stops.Length == 0)
            throw new ArgumentException("A gradient needs at least one stop.", nameof(stops));

        _stops = new GradientStop[stops.Length];
        for (var i = 0; i < stops.Length; i++)
            _stops[i] = stops[i] with { Position = Math.Clamp(stops[i].Position, 0f, 1f) };

        // Stable insertion sort keeps caller order for equal positions (hard color steps).
        for (var i = 1; i < _stops.Length; i++)
        {
            var current = _stops[i];
            var j = i - 1;
            while (j >= 0 && _stops[j].Position > current.Position)
            {
                _stops[j + 1] = _stops[j];
                j--;
            }

            _stops[j + 1] = current;
        }
    }

    /// <summary>
    /// Creates a two-stop gradient from <paramref name="from"/> (0) to <paramref name="to"/> (1).
    /// </summary>
    public ColorGradient(Color from, Color to)
        : this(new GradientStop(0f, from), new GradientStop(1f, to)) { }

    /// <summary>Gets the stops, sorted by position.</summary>
    public IReadOnlyList<GradientStop> Stops => _stops;

    /// <summary>
    /// Evaluates the gradient at <paramref name="t"/> (clamped to 0–1).
    /// </summary>
    public Color Evaluate(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (t <= _stops[0].Position)
            return _stops[0].Color;
        if (t >= _stops[^1].Position)
            return _stops[^1].Color;

        for (var i = 1; i < _stops.Length; i++)
        {
            var b = _stops[i];
            if (t > b.Position)
                continue;

            var a = _stops[i - 1];
            var span = b.Position - a.Position;
            if (span <= 1e-6f)
                return b.Color;

            var f = (t - a.Position) / span;
            return new Color(
                Lerp(a.Color.R, b.Color.R, f),
                Lerp(a.Color.G, b.Color.G, f),
                Lerp(a.Color.B, b.Color.B, f),
                Lerp(a.Color.A, b.Color.A, f)
            );
        }

        return _stops[^1].Color;
    }

    internal Color[] BuildLut(int size = 256)
    {
        var lut = new Color[size];
        var denom = Math.Max(1, size - 1);
        for (var i = 0; i < size; i++)
            lut[i] = Evaluate(i / (float)denom);
        return lut;
    }

    private static byte Lerp(byte a, byte b, float t) =>
        (byte)Math.Clamp((int)(a + (b - a) * t + 0.5f), 0, 255);
}
