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
using ChromaFx.Core.Exceptions;

namespace ChromaFx.Native.Codecs;

/// <summary>
/// Applies <see cref="DecodeLimits"/> from native header probes before pixel decode.
/// </summary>
internal static class NativeProbe
{
    internal static void EnsureStill(string format, int width, int height, int status)
    {
        if (status != 0 || width <= 0 || height <= 0)
            throw new ImageException($"{format} header is invalid or unsupported.");
        DecodeLimits.Current.EnsureDimensions(width, height, format);
    }

    internal static void EnsureAnimation(string format, int width, int height, int frames, int status)
    {
        if (status != 0 || width <= 0 || height <= 0)
            throw new ImageException($"{format} header is invalid or unsupported.");
        if (frames <= 1)
            DecodeLimits.Current.EnsureDimensions(width, height, format);
        else
            DecodeLimits.Current.EnsureAnimationBudget(width, height, frames, format);
    }
}
