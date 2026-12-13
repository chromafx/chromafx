/*
 * Copyright 2017–2020 JaCraig
 * Modifications Copyright 2023–2026 Ho Tzin Mein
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
using ChromaFx.IO.Encoders;

namespace ChromaFx.IO.Formats;

/// <summary>
/// Image format plugin contract (decode/encode + capability probes).
/// </summary>
public interface IImageFormat
{
    /// <summary>
    /// Gets the format id.
    /// </summary>
    ImageFormatKey Format { get; }

    /// <summary>
    /// File extensions this format recognizes (leading dot, typically lowercase).
    /// Empty when the plugin does not advertise extensions; <see cref="CanEncode"/> remains authoritative.
    /// </summary>
    IReadOnlyList<string> Extensions => [];

    /// <summary>
    /// Creates the encoder used by <c>Save(stream, format)</c>.
    /// The default calls <see cref="Encode"/>.
    /// </summary>
    IImageEncoder CreateEncoder() => new PluginImageEncoder(this);

    /// <summary>
    /// Determines whether this instance can decode the specified file name.
    /// </summary>
    bool CanDecode(string fileName);

    /// <summary>
    /// Determines whether this instance can decode the specified header.
    /// </summary>
    bool CanDecode(byte[] header);

    /// <summary>
    /// Determines whether this instance can decode the specified stream.
    /// </summary>
    bool CanDecode(Stream stream);

    /// <summary>
    /// Determines whether this instance can encode the specified file name.
    /// </summary>
    bool CanEncode(string fileName);

    /// <summary>
    /// Decodes the specified stream and returns an image.
    /// </summary>
    Image Decode(Stream stream);

    /// <summary>
    /// Encodes an image into the specified writer. Throws on failure.
    /// </summary>
    void Encode(BinaryWriter writer, Image image);
}
