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
using ChromaFx.Core.Colors;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Resampling;

/// <summary>
/// Radial lens distortion. Positive <see cref="Amount"/> bulges the centre outward (barrel);
/// negative pinches it inward (pincushion). Zero-mean around the mid-edges, so the frame keeps
/// its framing instead of zoom-cropping. Barrel corners that sample outside the source take
/// <see cref="Border"/>. Same warp as Retro <c>Crt</c>.
/// </summary>
/// <param name="amount">Distortion amount (−0.5…0.5). Positive = barrel, negative = pincushion. Default 0.1.</param>
/// <param name="border">Fill for samples outside the source. <see langword="null"/> (default) uses opaque black.</param>
public sealed class LensDistortion(float amount = 0.1f, Color? border = null) : IFilter, IFilterInfo
{
    /// <summary>Gets the distortion amount (−0.5…0.5).</summary>
    public float Amount { get; } = Math.Clamp(amount, -0.5f, 0.5f);

    /// <summary>Gets the out-of-bounds fill.</summary>
    public Color Border { get; } = border ?? Color.Black;

    /// <inheritdoc />
    public bool ChangesSize => false;

    /// <inheritdoc />
    public bool IsDeterministic => true;

    /// <inheritdoc />
    public bool UsesSeed => false;

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        if (image.Width <= 0 || image.Height <= 0 || MathF.Abs(Amount) <= 1e-4f)
            return image;

        ApplyWarp(image, targetLocation.Normalize(image), Amount, Border);
        return image;
    }

    /// <summary>
    /// Shared zero-mean radial warp: source scale <c>1 + k × (r² − 1)</c>, clamped to 0.55–1.75,
    /// centred on the full image. Retro <c>Crt</c> calls this for its barrel bend.
    /// </summary>
    internal static void ApplyWarp(Image image, Rectangle target, float k, Color border)
    {
        var w = image.Width;
        var h = image.Height;
        var source = FilterBufferPool.RentTightCopy(image);
        try
        {
            var cx = (w - 1) * 0.5f;
            var cy = (h - 1) * 0.5f;
            var halfW = Math.Max(1f, cx);
            var halfH = Math.Max(1f, cy);
            var maxX = w - 1;
            var maxY = h - 1;

            Parallel.For(
                target.MinY,
                target.MaxY,
                y =>
                {
                    var row = image.GetRowSpan(y);
                    var ny = (y - cy) / halfH;
                    for (var x = target.Left; x < target.Right; x++)
                    {
                        var nx = (x - cx) / halfW;
                        var r2 = nx * nx + ny * ny;
                        var scale = 1f + k * (r2 - 1f);
                        scale = Math.Clamp(scale, 0.55f, 1.75f);
                        var sx = cx + (x - cx) * scale;
                        var sy = cy + (y - cy) * scale;
                        row[x] =
                            sx < 0f || sy < 0f || sx > maxX || sy > maxY
                                ? border
                                : PixelSampling.Bilinear(source, w, h, sx, sy);
                    }
                }
            );
        }
        finally
        {
            FilterBufferPool.Return(source);
        }
    }
}
