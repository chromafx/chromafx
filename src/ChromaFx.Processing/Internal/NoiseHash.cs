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
/// Stateless per-pixel hash noise: identical output for a given seed regardless of thread scheduling.
/// </summary>
internal static class NoiseHash
{
    /// <summary>Resolves an optional user seed to a concrete base seed.</summary>
    public static uint ResolveSeed(int? seed) => (uint)(seed ?? System.Random.Shared.Next());

    /// <summary>Uniform value in [0, 1).</summary>
    public static float Uniform(uint seed, int x, int y, uint channel)
    {
        var h = seed ^ ((uint)x * 374761393u) ^ ((uint)y * 668265263u) ^ (channel * 2246822519u);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        return (h >> 8) * (1f / 16777216f);
    }

    /// <summary>Uniform value in [-1, 1).</summary>
    public static float Signed(uint seed, int x, int y, uint channel) =>
        Uniform(seed, x, y, channel) * 2f - 1f;

    /// <summary>Approximately unit-variance Gaussian (Irwin–Hall, 4 taps).</summary>
    public static float Gaussian(uint seed, int x, int y, uint channel)
    {
        var c = channel * 4u;
        var sum =
            Uniform(seed, x, y, c)
            + Uniform(seed, x, y, c + 1u)
            + Uniform(seed, x, y, c + 2u)
            + Uniform(seed, x, y, c + 3u);
        return (sum - 2f) * 1.7320508f;
    }
}
