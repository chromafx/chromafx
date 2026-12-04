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

#ifndef CHROMA_LIMITS_H
#define CHROMA_LIMITS_H

#include <stdint.h>

/* SafeDefault fallbacks, used only when the caller passes 0 (or a negative frame cap).
 * C# always passes DecodeLimits.Current, so these are documentation / defensive defaults. */
#define CHROMA_DEFAULT_MAX_PIXELS 32000000ull
#define CHROMA_DEFAULT_MAX_TOTAL_PIXELS 128000000ull
#define CHROMA_DEFAULT_MAX_FRAMES 10000

static inline void chroma_limits_effective(
    uint64_t* max_pixels,
    uint64_t* max_total_pixels,
    int32_t* max_frames
)
{
    if (*max_pixels == 0)
        *max_pixels = CHROMA_DEFAULT_MAX_PIXELS;
    if (*max_total_pixels == 0)
        *max_total_pixels = CHROMA_DEFAULT_MAX_TOTAL_PIXELS;
    if (*max_frames <= 0)
        *max_frames = CHROMA_DEFAULT_MAX_FRAMES;
}

#endif
