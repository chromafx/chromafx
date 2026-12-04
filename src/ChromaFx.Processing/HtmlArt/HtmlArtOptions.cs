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

using ChromaFx.Processing.Terminal;

namespace ChromaFx.Processing.HtmlArt;

/// <summary>
/// Options for rendering an image as fixed-width colored HTML art.
/// </summary>
public sealed class HtmlArtOptions : BlockArtOptions
{
    /// <summary>
    /// When true (default), wrap the grid in a monospace <c>&lt;pre&gt;</c>.
    /// </summary>
    public bool WrapInPre { get; set; } = true;
}
