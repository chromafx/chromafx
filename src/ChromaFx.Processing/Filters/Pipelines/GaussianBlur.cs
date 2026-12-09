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
using ChromaFx.Processing.Filters;
using ChromaFx.Processing.Numerics;

namespace ChromaFx.Processing.Filters.Pipelines;

/// <summary>
/// Separable Gaussian blur (horizontal then vertical 1D convolution).
/// </summary>
/// <seealso cref="IFilter"/>
public class GaussianBlur : IFilter
{
    /// <summary>
    /// Default sigma when using the parameterless constructor.
    /// </summary>
    public const float DefaultSigma = 3f;

    /// <summary>
    /// Initializes a new instance with <see cref="DefaultSigma"/>.
    /// </summary>
    public GaussianBlur()
        : this(DefaultSigma) { }

    /// <summary>
    /// Initializes a new instance with the given sigma.
    /// Kernel radius is <c>⌈3σ⌉</c> (≈97% of the Gaussian integral), matching common practice.
    /// </summary>
    /// <param name="sigma">Standard deviation of the Gaussian (≥ 0). Values ≤ 0 are a no-op.</param>
    public GaussianBlur(float sigma)
        : this(sigma, DefaultRadius(sigma)) { }

    /// <summary>
    /// Initializes a new instance with explicit sigma and sample radius.
    /// </summary>
    /// <param name="sigma">Standard deviation of the Gaussian.</param>
    /// <param name="radius">Half-width of the 1D kernel (kernel length = 2·radius+1).</param>
    public GaussianBlur(float sigma, int radius)
    {
        Sigma = sigma;
        Radius = Math.Clamp(radius, 0, 1024);
    }

    /// <summary>
    /// Gets the Gaussian sigma.
    /// </summary>
    public float Sigma { get; }

    /// <summary>
    /// Gets the 1D kernel radius.
    /// </summary>
    public int Radius { get; }

    /// <summary>
    /// Default kernel radius for a sigma (<c>⌈3σ⌉</c>), matching ImageSharp's
    /// <c>GetDefaultGaussianRadius</c>.
    /// </summary>
    public static int DefaultRadius(float sigma)
    {
        if (sigma <= 0f)
            return 0;
        return (int)MathF.Ceiling(sigma * 3f);
    }

    /// <inheritdoc />
    public Image Apply(Image image, Rectangle targetLocation = default)
    {
        targetLocation = targetLocation.Normalize(image);
        if (Radius <= 0 || Sigma <= 0f)
            return image;

        var kernel = BuildKernel(Sigma, Radius);
        var width = image.Width;
        var height = image.Height;
        var stride = image.Stride;
        var temp = FilterBufferPool.RentCopy(image.PixelSpan);
        try
        {
            FilterParallelism.ForRows(
                new Rectangle(0, 0, width, height),
                y =>
                {
                    ConvolveRowHorizontal(
                        image.GetRowSpan(y),
                        temp.AsSpan(y * stride, width),
                        kernel,
                        Radius
                    );
                }
            );

            var top = targetLocation.MinY;
            var bottom = targetLocation.MaxY;
            var left = targetLocation.Left;
            var right = targetLocation.Right;
            FilterParallelism.For(
                left,
                right,
                (right - left) * (bottom - top),
                x =>
                    ConvolveColumnVertical(
                        temp,
                        image,
                        x,
                        top,
                        bottom,
                        kernel,
                        Radius,
                        height,
                        stride
                    )
            );
        }
        finally
        {
            FilterBufferPool.Return(temp);
        }

        return image;
    }

    private static float[] BuildKernel(float sigma, int radius)
    {
        var length = radius * 2 + 1;
        var kernel = new float[length];
        var twoSigmaSq = 2f * sigma * sigma;
        float sum = 0f;
        for (var i = 0; i < length; i++)
        {
            var x = i - radius;
            var w = MathF.Exp(-(x * x) / twoSigmaSq);
            kernel[i] = w;
            sum += w;
        }

        if (sum > 0f)
        {
            var inv = 1f / sum;
            for (var i = 0; i < length; i++)
                kernel[i] *= inv;
        }

        return kernel;
    }

    private static void ConvolveRowHorizontal(
        ReadOnlySpan<Color> src,
        Span<Color> dst,
        float[] kernel,
        int radius
    )
    {
        var width = src.Length;
        if (width == 0)
            return;

        for (var x = 0; x < width; x++)
        {
            float r = 0,
                g = 0,
                b = 0,
                a = 0;
            for (var k = -radius; k <= radius; k++)
            {
                var sx = x + k;
                if (sx < 0)
                    sx = 0;
                else if (sx >= width)
                    sx = width - 1;
                var w = kernel[k + radius];
                var p = src[sx];
                r += p.R * w;
                g += p.G * w;
                b += p.B * w;
                a += p.A * w;
            }

            // Blur all channels (ImageSharp GaussianBlur preserveAlpha: false).
            dst[x].R = (byte)Math.Clamp((int)(r + 0.5f), 0, 255);
            dst[x].G = (byte)Math.Clamp((int)(g + 0.5f), 0, 255);
            dst[x].B = (byte)Math.Clamp((int)(b + 0.5f), 0, 255);
            dst[x].A = (byte)Math.Clamp((int)(a + 0.5f), 0, 255);
        }
    }

    private static void ConvolveColumnVertical(
        Color[] temp,
        Image image,
        int x,
        int top,
        int bottom,
        float[] kernel,
        int radius,
        int height,
        int stride
    )
    {
        if (top >= bottom)
            return;

        for (var y = top; y < bottom; y++)
        {
            float r = 0,
                g = 0,
                b = 0,
                a = 0;
            for (var k = -radius; k <= radius; k++)
            {
                var sy = y + k;
                if (sy < 0)
                    sy = 0;
                else if (sy >= height)
                    sy = height - 1;
                var w = kernel[k + radius];
                var p = temp[sy * stride + x];
                r += p.R * w;
                g += p.G * w;
                b += p.B * w;
                a += p.A * w;
            }

            ref var outPx = ref image.GetRowSpan(y)[x];
            outPx.R = (byte)Math.Clamp((int)(r + 0.5f), 0, 255);
            outPx.G = (byte)Math.Clamp((int)(g + 0.5f), 0, 255);
            outPx.B = (byte)Math.Clamp((int)(b + 0.5f), 0, 255);
            outPx.A = (byte)Math.Clamp((int)(a + 0.5f), 0, 255);
        }
    }
}
