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

using ChromaFx.Core;
using ChromaFx.Core.Colors;

namespace ChromaFx.Processing.Procedural;

/// <summary>
/// Perlin noise helper class
/// </summary>
public static class PerlinNoise
{
    /// <summary>
    /// Generates perlin noise
    /// </summary>
    /// <param name="width">Width of the resulting image</param>
    /// <param name="height">Height of the resulting image</param>
    /// <param name="maxRgbValue">MaxRGBValue</param>
    /// <param name="minRgbValue">MinRGBValue</param>
    /// <param name="frequency">Frequency</param>
    /// <param name="amplitude">Amplitude</param>
    /// <param name="persistence">Persistence</param>
    /// <param name="octaves">Octaves</param>
    /// <param name="seed">Random seed</param>
    /// <returns>An image containing perlin noise</returns>
    public static Image Generate(
        int width,
        int height,
        float maxRgbValue,
        float minRgbValue,
        float frequency,
        float amplitude,
        float persistence,
        int octaves,
        int seed
    )
    {
        var returnValue = new Image(width, height);
        var noise = GenerateNoise(seed, width, height);
        FilterParallelism.For(
            0,
            height,
            width * height,
            y =>
            {
                var row = returnValue.GetRowSpan(y);
                for (var x = 0; x < width; ++x)
                {
                    var value = GetValue(
                        x,
                        y,
                        width,
                        height,
                        frequency,
                        amplitude,
                        persistence,
                        octaves,
                        noise
                    );
                    value = value * 0.5f + 0.5f;
                    value *= 255;
                    var rgbValue = (byte)value.Clamp(minRgbValue, maxRgbValue);
                    row[x] = new Color(rgbValue, rgbValue, rgbValue);
                }
            }
        );

        return returnValue;
    }

    /// <summary>
    /// Fills a tightly packed luma buffer (same byte mapping as <see cref="Generate"/> RGB).
    /// </summary>
    internal static void FillLuma(
        byte[] dest,
        int width,
        int height,
        float maxRgbValue,
        float minRgbValue,
        float frequency,
        float amplitude,
        float persistence,
        int octaves,
        int seed
    )
    {
        ArgumentNullException.ThrowIfNull(dest);
        if (dest.Length < width * height)
            throw new ArgumentException("Destination is too short.", nameof(dest));

        var noise = GenerateNoise(seed, width, height);
        FilterParallelism.For(
            0,
            height,
            width * height,
            y =>
            {
                var rowOffset = y * width;
                for (var x = 0; x < width; ++x)
                {
                    var value = GetValue(
                        x,
                        y,
                        width,
                        height,
                        frequency,
                        amplitude,
                        persistence,
                        octaves,
                        noise
                    );
                    value = value * 0.5f + 0.5f;
                    value *= 255;
                    dest[rowOffset + x] = (byte)value.Clamp(minRgbValue, maxRgbValue);
                }
            }
        );
    }

    private static float[,] GenerateNoise(int seed, int width, int height)
    {
        var noise = new float[width, height];
        var randomGenerator = new Random(seed);
        for (var x = 0; x < width; ++x)
        {
            for (var y = 0; y < height; ++y)
            {
                noise[x, y] = ((float)randomGenerator.NextDouble() - 0.5f) * 2.0f;
            }
        }

        return noise;
    }

    private static float GetSmoothNoise(float x, float y, int width, int height, float[,] noise)
    {
        if (noise == null)
            return 0.0f;
        var fractionX = x - (int)x;
        var fractionY = y - (int)y;
        var x1 = ((int)x + width) % width;
        var y1 = ((int)y + height) % height;
        var x2 = ((int)x + width - 1) % width;
        var y2 = ((int)y + height - 1) % height;

        var finalValue = 0.0f;
        finalValue += fractionX * fractionY * noise[x1, y1];
        finalValue += fractionX * (1 - fractionY) * noise[x1, y2];
        finalValue += (1 - fractionX) * fractionY * noise[x2, y1];
        finalValue += (1 - fractionX) * (1 - fractionY) * noise[x2, y2];

        return finalValue;
    }

    private static float GetValue(
        int x,
        int y,
        int width,
        int height,
        float frequency,
        float amplitude,
        float persistence,
        int octaves,
        float[,] noise
    )
    {
        if (noise == null)
            return 0.0f;
        var finalValue = 0.0f;
        for (var i = 0; i < octaves; ++i)
        {
            finalValue +=
                GetSmoothNoise(x * frequency, y * frequency, width, height, noise) * amplitude;
            frequency *= 2.0f;
            amplitude *= persistence;
        }

        finalValue = finalValue.Clamp(-1.0f, 1.0f);
        return finalValue;
    }
}
