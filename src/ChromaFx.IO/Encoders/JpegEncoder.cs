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
using ChromaFx.IO.Formats;
using ChromaFx.IO.Formats.Jpeg.Format.Enums;

namespace ChromaFx.IO.Encoders;

/// <summary>
/// JPEG encoder options.
/// </summary>
public sealed class JpegEncoder : IImageEncoder
{
    /// <summary>
    /// Gets or sets JPEG quality (1–100). Default is 90.
    /// </summary>
    public int Quality { get; set; } = 90;

    /// <summary>
    /// Gets or sets chroma subsampling. Default is <see cref="JpegChromaSubsample.Ratio420"/>.
    /// Use <see cref="JpegChromaSubsample.Ratio444"/> for no chroma downsampling.
    /// </summary>
    public JpegChromaSubsample Subsample { get; set; } = JpegChromaSubsample.Ratio420;

    /// <inheritdoc />
    public ImageFormatKey Format => ManagedFormats.Jpeg;

    /// <inheritdoc />
    public void Encode(Stream stream, Image image)
    {
        var quality = Math.Clamp(Quality, 1, 100);
        var subsample = Subsample switch
        {
            JpegChromaSubsample.Ratio444 => JpegSubsample.Ratio444,
            _ => JpegSubsample.Ratio420,
        };
        EncoderIO.Write(
            stream,
            image,
            (w, img) => new Formats.Jpeg.Format.File().Write(w, img, quality, subsample)
        );
    }
}
