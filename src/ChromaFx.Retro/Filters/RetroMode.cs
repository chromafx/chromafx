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
using ChromaFx.Processing.Filters;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Retro.Filters;

/// <summary>
/// Nearest-neighbor resize to a target resolution (e.g. 320×200 Mode 13h-style).
/// Fun resolution snap — not a hardware mode emulator.
/// </summary>
/// <param name="width">Target width (≥ 1). Default 320.</param>
/// <param name="height">Target height (≥ 1). Default 200.</param>
/// <param name="aspectMode">Aspect-ratio handling mode. Default <see cref="ResizeMode.Stretch"/>.</param>
public sealed class RetroMode(
    int width = 320,
    int height = 200,
    ResizeMode aspectMode = ResizeMode.Stretch
) : IFilter, IFilterInfo
{
    /// <summary>
    /// Gets the target width.
    /// </summary>
    public int Width { get; } = width;

    /// <summary>
    /// Gets the target height.
    /// </summary>
    public int Height { get; } = height;

    /// <summary>
    /// Gets the aspect-ratio handling mode.
    /// </summary>
    public ResizeMode AspectMode { get; } = aspectMode;

    /// <inheritdoc />
    public bool ChangesSize => true;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <summary>
    /// Applies nearest-neighbor resize to the whole image (partial <paramref name="targetLocation"/> is ignored).
    /// </summary>
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return image;

        var w = Math.Max(1, Width);
        var h = Math.Max(1, Height);
        if (image.Width == w && image.Height == h)
            return image;

        switch (AspectMode)
        {
            case ResizeMode.Fit:
            {
                var (fw, fh) = Resize.FitWithin(image.Width, image.Height, w, h, allowUpscale: true);
                if (fw != image.Width || fh != image.Height)
                    new Resize(fw, fh, ResamplingFilter.NearestNeighbor).Apply(image);
                break;
            }
            case ResizeMode.Cover:
            {
                var scale = Math.Max((double)w / image.Width, (double)h / image.Height);
                var sw = Math.Max(w, (int)Math.Round(image.Width * scale));
                var sh = Math.Max(h, (int)Math.Round(image.Height * scale));
                new Resize(sw, sh, ResamplingFilter.NearestNeighbor).Apply(image);
                var x = (sw - w) / 2;
                var y = (sh - h) / 2;
                new Crop().Apply(image, new Rectangle(x, y, w, h));
                break;
            }
            case ResizeMode.Pad:
            {
                var (fw, fh) = Resize.FitWithin(image.Width, image.Height, w, h, allowUpscale: true);
                if (fw != image.Width || fh != image.Height)
                    new Resize(fw, fh, ResamplingFilter.NearestNeighbor).Apply(image);
                if (image.Width != w || image.Height != h)
                    new ResizeCanvas(w, h, ResizeAnchor.Center).Apply(image);
                break;
            }
            default:
                new Resize(w, h, ResamplingFilter.NearestNeighbor).Apply(image);
                break;
        }

        return image;
    }
}
