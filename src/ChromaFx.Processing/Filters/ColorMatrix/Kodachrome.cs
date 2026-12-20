/*
 * Copyright 2017–2020 JaCraig
 * Modifications Copyright 2023–2025 Ho Tzin Mein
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

using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.ColorMatrix;

/// <summary>
/// Kodachrome color matrix
/// </summary>
/// <seealso cref="MatrixFilterBase" />
/// <param name="strength">Effect strength (0–1). Default 1 reproduces the full matrix.</param>
public class Kodachrome(float strength = 1f) : MatrixFilterBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Kodachrome"/> class at full strength.
    /// </summary>
    public Kodachrome() : this(1f) { }

    /// <summary>
    /// Gets the effect strength (0–1).
    /// </summary>
    public float Strength { get; } = Math.Clamp(strength, 0f, 1f);

    /// <summary>
    /// Gets the matrix.
    /// </summary>
    /// <value>
    /// The matrix.
    /// </value>
    public override Matrix5x5 Matrix
    {
        get
        {
            var s = Strength;
            var inv = 1f - s;
            return new(
                inv + s * 0.6997023f,
                0f,
                0f,
                0f,
                0f,
                0f,
                inv + s * 0.4609577f,
                0f,
                0f,
                0f,
                0f,
                0f,
                inv + s * 0.397218f,
                0f,
                0f,
                0f,
                0f,
                0f,
                1f,
                0f,
                s * 0.005f,
                s * -0.005f,
                s * 0.005f,
                0f,
                1f
            );
        }
    }
}
