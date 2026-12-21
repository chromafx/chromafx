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

internal static class GradientCompositing
{
    public const int LutSize = 1024;

    /// <summary>Source-over composite of <paramref name="src"/> scaled by <paramref name="opacity"/>.</summary>
    public static void Over(ref Color dst, Color src, float opacity)
    {
        var a = src.A / 255f * opacity;
        if (a <= 0f)
            return;
        if (a >= 1f)
        {
            dst = new Color(src.R, src.G, src.B, 255);
            return;
        }

        var inv = 1f - a;
        dst = new Color(
            (byte)(src.R * a + dst.R * inv + 0.5f),
            (byte)(src.G * a + dst.G * inv + 0.5f),
            (byte)(src.B * a + dst.B * inv + 0.5f),
            (byte)Math.Min(255f, a * 255f + dst.A * inv + 0.5f)
        );
    }
}
