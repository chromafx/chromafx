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

namespace ChromaFx.Processing.Filters.Resampling;

/// <summary>
/// Aspect-ratio handling mode when resizing to target dimensions.
/// </summary>
public enum ResizeMode
{
    /// <summary>Stretch directly to the target width and height.</summary>
    Stretch = 0,

    /// <summary>Fit inside the target bounds while preserving aspect ratio.</summary>
    Fit = 1,

    /// <summary>Scale to fill the target bounds while preserving aspect ratio, then crop excess.</summary>
    Cover = 2,

    /// <summary>Fit inside the target bounds while preserving aspect ratio, then pad to the target size.</summary>
    Pad = 3,
}
