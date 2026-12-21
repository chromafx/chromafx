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

#nullable enable

using System.Globalization;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Normalization;

/// <summary>
/// 3D color lookup table applied with tetrahedral interpolation. Load an Adobe / Resolve
/// <c>.cube</c> file with <see cref="FromCube(string)"/> or build one with <see cref="Identity"/>.
/// Alpha is preserved. Use <c>Mix</c> (or the fluent <c>Lut3D(lut, amount)</c>) for partial strength.
/// </summary>
public sealed class Lut3D : IFilter, IFilterInfo
{
    /// <summary>Largest accepted lattice size per axis (DoS guard; 65 covers common grading LUTs).</summary>
    public const int MaxSize = 65;

    private readonly float[] _data;
    private readonly float[] _domainMin;
    private readonly float[] _domainScale;

    /// <summary>
    /// Creates a LUT from a lattice of RGB triples (0–1), red varying fastest, then green, then blue.
    /// </summary>
    /// <param name="size">Lattice points per axis (2–<see cref="MaxSize"/>).</param>
    /// <param name="data">Exactly <c>size³ × 3</c> floats.</param>
    /// <param name="domainMin">Input domain minimum per channel. Default (0, 0, 0).</param>
    /// <param name="domainMax">Input domain maximum per channel. Default (1, 1, 1).</param>
    public Lut3D(
        int size,
        float[] data,
        (float R, float G, float B)? domainMin = null,
        (float R, float G, float B)? domainMax = null
    )
    {
        ArgumentNullException.ThrowIfNull(data);
        if (size < 2 || size > MaxSize)
            throw new ArgumentOutOfRangeException(nameof(size), $"LUT size must be 2–{MaxSize}.");
        if (data.Length != size * size * size * 3)
            throw new ArgumentException("LUT data length must be size³ × 3.", nameof(data));

        var min = domainMin ?? (0f, 0f, 0f);
        var max = domainMax ?? (1f, 1f, 1f);
        Size = size;
        _data = data;
        _domainMin = [min.R, min.G, min.B];
        _domainScale =
        [
            1f / Math.Max(1e-6f, max.R - min.R),
            1f / Math.Max(1e-6f, max.G - min.G),
            1f / Math.Max(1e-6f, max.B - min.B),
        ];
    }

    /// <summary>Gets the lattice points per axis.</summary>
    public int Size { get; }

    /// <summary>Gets the optional <c>TITLE</c> from a parsed <c>.cube</c> file.</summary>
    public string? Title { get; private init; }

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <summary>
    /// Creates an identity LUT (output equals input) of the given size.
    /// </summary>
    public static Lut3D Identity(int size = 17)
    {
        if (size < 2 || size > MaxSize)
            throw new ArgumentOutOfRangeException(nameof(size), $"LUT size must be 2–{MaxSize}.");

        var data = new float[size * size * size * 3];
        var scale = 1f / (size - 1);
        var i = 0;
        for (var b = 0; b < size; b++)
        for (var g = 0; g < size; g++)
        for (var r = 0; r < size; r++)
        {
            data[i++] = r * scale;
            data[i++] = g * scale;
            data[i++] = b * scale;
        }

        return new Lut3D(size, data);
    }

    /// <summary>
    /// Parses a 3D <c>.cube</c> LUT from text.
    /// </summary>
    /// <exception cref="FormatException">The text is not a valid 3D cube LUT.</exception>
    public static Lut3D FromCube(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        using var reader = new StringReader(text);
        return FromCube(reader);
    }

    /// <summary>
    /// Parses a 3D <c>.cube</c> LUT from a reader. Sizes above <see cref="MaxSize"/> and 1D LUTs are rejected.
    /// </summary>
    /// <exception cref="FormatException">The input is not a valid 3D cube LUT.</exception>
    public static Lut3D FromCube(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        string? title = null;
        var size = 0;
        (float R, float G, float B) min = (0f, 0f, 0f);
        (float R, float G, float B) max = (1f, 1f, 1f);
        float[]? data = null;
        var count = 0;
        Span<float> triple = stackalloc float[3];

        string? raw;
        while ((raw = reader.ReadLine()) is not null)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;

            if (char.IsLetter(line[0]))
            {
                var space = line.IndexOf(' ');
                var keyword = space < 0 ? line : line[..space];
                var rest = space < 0 ? string.Empty : line[(space + 1)..].Trim();
                switch (keyword.ToUpperInvariant())
                {
                    case "TITLE":
                        title = rest.Trim('"');
                        break;
                    case "LUT_3D_SIZE":
                        if (data is not null)
                            throw new FormatException("Duplicate LUT_3D_SIZE.");
                        if (!int.TryParse(rest, NumberStyles.Integer, CultureInfo.InvariantCulture, out size)
                            || size < 2 || size > MaxSize)
                            throw new FormatException($"LUT_3D_SIZE must be 2–{MaxSize}.");
                        data = new float[size * size * size * 3];
                        break;
                    case "LUT_1D_SIZE":
                        throw new FormatException("1D cube LUTs are not supported.");
                    case "DOMAIN_MIN":
                        ParseTriple(rest, triple, "DOMAIN_MIN");
                        min = (triple[0], triple[1], triple[2]);
                        break;
                    case "DOMAIN_MAX":
                        ParseTriple(rest, triple, "DOMAIN_MAX");
                        max = (triple[0], triple[1], triple[2]);
                        break;
                    default:
                        // Unknown keywords (e.g. LUT_IN_VIDEO_RANGE) are ignored.
                        break;
                }

                continue;
            }

            if (data is null)
                throw new FormatException("LUT data appears before LUT_3D_SIZE.");
            if (count >= data.Length)
                throw new FormatException("LUT has more data rows than LUT_3D_SIZE³.");

            ParseTriple(line, triple, "data row");
            data[count++] = triple[0];
            data[count++] = triple[1];
            data[count++] = triple[2];
        }

        if (data is null)
            throw new FormatException("Missing LUT_3D_SIZE.");
        if (count != data.Length)
            throw new FormatException($"Expected {data.Length / 3} data rows, found {count / 3}.");

        return new Lut3D(size, data, min, max) { Title = title };
    }

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return image;

        targetLocation = targetLocation.Normalize(image);
        FilterParallelism.ForRows(
            targetLocation,
            y =>
            {
                var row = image.GetRowSpan(y);
                for (var x = targetLocation.Left; x < targetLocation.Right; x++)
                {
                    ref var p = ref row[x];
                    p = Sample(p);
                }
            }
        );

        return image;
    }

    private Color Sample(Color c)
    {
        var n = Size;
        var maxIdx = n - 1;
        var fr = Math.Clamp((c.R / 255f - _domainMin[0]) * _domainScale[0], 0f, 1f) * maxIdx;
        var fg = Math.Clamp((c.G / 255f - _domainMin[1]) * _domainScale[1], 0f, 1f) * maxIdx;
        var fb = Math.Clamp((c.B / 255f - _domainMin[2]) * _domainScale[2], 0f, 1f) * maxIdx;

        var r0 = Math.Min((int)fr, maxIdx - 1);
        var g0 = Math.Min((int)fg, maxIdx - 1);
        var b0 = Math.Min((int)fb, maxIdx - 1);
        var dr = fr - r0;
        var dg = fg - g0;
        var db = fb - b0;

        var sr = 3;
        var sg = n * 3;
        var sb = n * n * 3;
        var i000 = b0 * sb + g0 * sg + r0 * sr;
        var i100 = i000 + sr;
        var i010 = i000 + sg;
        var i001 = i000 + sb;
        var i110 = i100 + sg;
        var i101 = i100 + sb;
        var i011 = i010 + sb;
        var i111 = i110 + sb;

        // Tetrahedral interpolation: pick the tetrahedron containing (dr, dg, db).
        int a, b;
        float w0, w1, w2, w3;
        if (dr >= dg)
        {
            if (dg >= db)
            {
                (a, b) = (i100, i110);
                (w0, w1, w2, w3) = (1f - dr, dr - dg, dg - db, db);
            }
            else if (dr >= db)
            {
                (a, b) = (i100, i101);
                (w0, w1, w2, w3) = (1f - dr, dr - db, db - dg, dg);
            }
            else
            {
                (a, b) = (i001, i101);
                (w0, w1, w2, w3) = (1f - db, db - dr, dr - dg, dg);
            }
        }
        else
        {
            if (db >= dg)
            {
                (a, b) = (i001, i011);
                (w0, w1, w2, w3) = (1f - db, db - dg, dg - dr, dr);
            }
            else if (db >= dr)
            {
                (a, b) = (i010, i011);
                (w0, w1, w2, w3) = (1f - dg, dg - db, db - dr, dr);
            }
            else
            {
                (a, b) = (i010, i110);
                (w0, w1, w2, w3) = (1f - dg, dg - dr, dr - db, db);
            }
        }

        var d = _data;
        var outR = w0 * d[i000] + w1 * d[a] + w2 * d[b] + w3 * d[i111];
        var outG = w0 * d[i000 + 1] + w1 * d[a + 1] + w2 * d[b + 1] + w3 * d[i111 + 1];
        var outB = w0 * d[i000 + 2] + w1 * d[a + 2] + w2 * d[b + 2] + w3 * d[i111 + 2];
        return new Color(ToByte(outR), ToByte(outG), ToByte(outB), c.A);
    }

    private static void ParseTriple(string text, Span<float> dest, string what)
    {
        var parts = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3)
            throw new FormatException($"Invalid {what}: expected three numbers.");
        for (var i = 0; i < 3; i++)
        {
            if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out dest[i]))
                throw new FormatException($"Invalid {what}: '{parts[i]}' is not a number.");
        }
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)(v * 255f + 0.5f), 0, 255);
}
