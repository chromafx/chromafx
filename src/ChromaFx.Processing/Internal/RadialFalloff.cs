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
/// Radial falloff shared by <c>Spotlight</c> and <c>Mask.Radial</c>. Distances are measured in
/// short-side units (distance / min(width, height)) so shapes stay circular and resolution-independent.
/// </summary>
internal static class RadialFalloff
{
    /// <summary>Hermite smoothstep of <paramref name="x"/> between the two edges.</summary>
    public static float SmoothStep(float edge0, float edge1, float x)
    {
        if (edge1 <= edge0)
            return x < edge0 ? 0f : 1f;
        var t = Math.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>Reciprocal of the image short side (0 for empty images).</summary>
    public static float InverseShortSide(int width, int height)
    {
        var shortSide = Math.Min(width, height);
        return shortSide > 0 ? 1f / shortSide : 0f;
    }

    /// <summary>Distance of pixel center (<paramref name="x"/>, <paramref name="y"/>) from the center, in short-side units.</summary>
    public static float Distance(int x, int y, float centerX, float centerY, float inverseShortSide)
    {
        var dx = (x + 0.5f - centerX) * inverseShortSide;
        var dy = (y + 0.5f - centerY) * inverseShortSide;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>Gaussian bump: 1 at the center, ~0.37 at <paramref name="radius"/>.</summary>
    public static float Gaussian(float distance, float radius)
    {
        if (radius <= 0f)
            return 0f;
        var t = distance / radius;
        return MathF.Exp(-t * t);
    }
}
