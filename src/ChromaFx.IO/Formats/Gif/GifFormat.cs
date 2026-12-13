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

using ChromaFx.IO.Encoders;

namespace ChromaFx.IO.Formats.Gif;

/// <summary>
/// Gif format
/// </summary>
/// <seealso cref="FormatBase" />
internal class GifFormat : AnimationFormatBase
{
    /// <summary>
    /// Gets the format.
    /// </summary>
    /// <value>
    /// The format.
    /// </value>
    public override ImageFormatKey Format => ManagedFormats.Gif;

    /// <inheritdoc />
    public override IReadOnlyList<string> Extensions { get; } = [".gif"];

    /// <inheritdoc />
    public override IImageEncoder CreateEncoder() => new GifEncoder();

    /// <inheritdoc />
    public override IAnimationEncoder CreateAnimationEncoder() => new GifEncoder();

    /// <summary>
    /// Gets the decoder.
    /// </summary>
    /// <value>
    /// The decoder.
    /// </value>
    private protected override IDecoder Decoder => new Decoder();

    /// <summary>
    /// Gets the encoder.
    /// </summary>
    /// <value>
    /// The encoder.
    /// </value>
    private protected override IFormatEncoder Encoder => new Encoder();
}
