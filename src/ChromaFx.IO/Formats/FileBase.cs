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

using ChromaFx.Core;

namespace ChromaFx.IO.Formats;

/// <summary>
/// File base class
/// </summary>
/// <seealso cref="IFile" />
internal abstract class FileBase : IFile
{
    /// <summary>
    /// When true, animated formats may stop after the first image frame (still <see cref="Image.Load"/>).
    /// </summary>
    public bool StopAfterFirstFrame { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileBase"/> class.
    /// </summary>
    protected FileBase() { }

    /// <summary>
    /// Performs an implicit conversion from <see cref="FileBase"/> to <see cref="Animation"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>
    /// The result of the conversion.
    /// </returns>
    public static implicit operator Animation(FileBase value)
    {
        if (value == null)
            return null;
        return value.ToAnimation();
    }

    /// <summary>
    /// Performs an implicit conversion from <see cref="File"/> to <see cref="Image"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The result of the conversion.</returns>
    public static implicit operator Image(FileBase value)
    {
        if (value == null)
            return null;
        return value.ToImage();
    }

    /// <summary>
    /// Decodes the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>This.</returns>
    public abstract FileBase Decode(Stream stream);

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="image">The image.</param>
    public abstract void Write(BinaryWriter stream, Image image);

    /// <summary>
    /// Writes to the specified stream.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="animation">The animation.</param>
    public abstract void Write(BinaryWriter writer, Animation animation);

    /// <summary>
    /// Converts the file to an animation.
    /// </summary>
    /// <returns>The animation version of the file.</returns>
    protected abstract Animation ToAnimation();

    /// <summary>
    /// Converts the file to an image.
    /// </summary>
    /// <returns>The image version of the file.</returns>
    protected abstract Image ToImage();
}
