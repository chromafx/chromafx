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

namespace ChromaFx.Processing.Filters.Overlays;

/// <summary>
/// Controls how the overlay image in <see cref="Blend"/> is sized to the target region.
/// </summary>
public enum BlendOverlaySizing
{
    /// <summary>No resizing; sample 1:1 from the overlay top-left.</summary>
    None = 0,

    /// <summary>Stretch the overlay to match the target region dimensions.</summary>
    Stretch = 1,

    /// <summary>Scale the overlay proportionally to fit inside the target region, centered.</summary>
    Fit = 2,

    /// <summary>Scale the overlay proportionally to cover the target region, centered.</summary>
    Cover = 3,
}
