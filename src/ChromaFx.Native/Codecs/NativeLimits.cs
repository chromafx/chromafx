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

namespace ChromaFx.Native.Codecs;

/// <summary>Maps ambient <see cref="DecodeLimits.Current"/> onto native chroma_* limit parameters.</summary>
internal static class NativeLimits
{
    internal static void Current(out ulong maxPixels, out ulong maxTotalPixels, out int maxFrames)
    {
        var limits = DecodeLimits.Current;
        maxPixels = (ulong)Math.Max(0, limits.MaxPixels);
        maxTotalPixels = (ulong)Math.Max(0, limits.MaxTotalPixels);
        maxFrames = Math.Max(0, limits.MaxFrames);
    }
}
