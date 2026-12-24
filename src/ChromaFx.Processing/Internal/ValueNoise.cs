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
/// Stateless seeded value noise on continuous coordinates. Callers pass resolution-normalized
/// coordinates (e.g. pixel / short side) so textures look the same at any image size.
/// </summary>
internal static class ValueNoise
{
    /// <summary>Smoothly interpolated lattice noise in [0, 1).</summary>
    public static float Sample(uint seed, float u, float v, uint channel = 0)
    {
        var fx = MathF.Floor(u);
        var fy = MathF.Floor(v);
        var ix = (int)fx;
        var iy = (int)fy;
        var tx = Fade(u - fx);
        var ty = Fade(v - fy);

        var a = NoiseHash.Uniform(seed, ix, iy, channel);
        var b = NoiseHash.Uniform(seed, ix + 1, iy, channel);
        var c = NoiseHash.Uniform(seed, ix, iy + 1, channel);
        var d = NoiseHash.Uniform(seed, ix + 1, iy + 1, channel);

        var top = a + (b - a) * tx;
        var bottom = c + (d - c) * tx;
        return top + (bottom - top) * ty;
    }

    /// <summary>Fractal sum of <paramref name="octaves"/> octaves (lacunarity 2, gain 0.5), normalized to [0, 1).</summary>
    public static float Fractal(uint seed, float u, float v, int octaves, uint channel = 0)
    {
        var sum = 0f;
        var amplitude = 1f;
        var norm = 0f;
        var frequency = 1f;
        for (var o = 0; o < octaves; o++)
        {
            sum += Sample(seed, u * frequency, v * frequency, channel + (uint)o * 31u) * amplitude;
            norm += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }

        return norm > 0f ? sum / norm : 0f;
    }

    private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
}
