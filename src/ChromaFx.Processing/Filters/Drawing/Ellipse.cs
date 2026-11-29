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

using System.Numerics;
using ChromaFx.Core;
using ChromaFx.Core.Colors;

namespace ChromaFx.Processing.Filters.Drawing;

/// <summary>
/// Ellipse drawing class
/// </summary>
/// <seealso cref="ShapeFilterBase"/>
/// <remarks>
/// Initializes a new instance of the <see cref="Ellipse"/> class.
/// </remarks>
/// <param name="color">The color.</param>
/// <param name="fill">if set to <c>true</c> [fill].</param>
/// <param name="width">The width.</param>
/// <param name="height">The height.</param>
/// <param name="center">The center.</param>
public class Ellipse(Color color, bool fill, int width, int height, Vector2 center)
    : ShapeFilterBase(color)
{
    /// <summary>
    /// Gets or sets the center.
    /// </summary>
    /// <value>The center.</value>
    public Vector2 Center { get; set; } = center;

    /// <summary>
    /// Gets or sets a value indicating whether this <see cref="Ellipse"/> is fill.
    /// </summary>
    /// <value><c>true</c> if fill; otherwise, <c>false</c>.</value>
    public bool Fill { get; set; } = fill;

    /// <summary>
    /// Gets or sets the height.
    /// </summary>
    /// <value>The height.</value>
    public int Height { get; set; } = height;

    /// <summary>
    /// Gets or sets the width.
    /// </summary>
    /// <value>The width.</value>
    public int Width { get; set; } = width;

    /// <summary>
    /// Applies the specified image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="targetLocation">The target location.</param>
    /// <returns></returns>
    public override Image Apply(Image image, Numerics.Rectangle targetLocation = default)
    {
        targetLocation =
            targetLocation == default
                ? new Numerics.Rectangle(0, 0, image.Width, image.Height)
                : targetLocation.Clamp(image);
        if (Fill)
            DrawFilledEllipse(image, targetLocation);
        else
            DrawEllipse(image, targetLocation);
        return image;
    }

    private void DrawEllipse(Image image, Numerics.Rectangle targetLocation)
    {
        var a = Math.Max(Width, 1);
        var b = Math.Max(Height, 1);
        var cx = (int)Center.X;
        var cy = (int)Center.Y;
        // Midpoint lattice, then soften with local coverage samples.
        var twoASquare = 2 * a * a;
        var twoBSquare = 2 * b * b;
        var x = a;
        var y = 0;
        var xChange = b * b * (1 - 2 * a);
        var yChange = a * a;
        var ellipseError = 0;
        var stoppingX = twoBSquare * a;
        var stoppingY = 0;
        while (stoppingX >= stoppingY)
        {
            PlotOutlineNeighborhood(image, cx, cy, x, y, a, b, targetLocation);
            ++y;
            stoppingY += twoASquare;
            ellipseError += yChange;
            yChange += twoASquare;
            if (2 * ellipseError + xChange > 0)
            {
                --x;
                stoppingX -= twoBSquare;
                ellipseError += xChange;
                xChange += twoBSquare;
            }
        }
        x = 0;
        y = b;
        xChange = b * b;
        yChange = a * a * (1 - 2 * b);
        ellipseError = 0;
        stoppingX = 0;
        stoppingY = twoASquare * b;
        while (stoppingX <= stoppingY)
        {
            PlotOutlineNeighborhood(image, cx, cy, x, y, a, b, targetLocation);
            ++x;
            stoppingX += twoBSquare;
            ellipseError += xChange;
            xChange += twoBSquare;
            if (2 * ellipseError + yChange > 0)
            {
                --y;
                stoppingY -= twoASquare;
                ellipseError += yChange;
                yChange += twoASquare;
            }
        }
    }

    private void DrawFilledEllipse(Image image, Numerics.Rectangle targetLocation)
    {
        var a = Math.Max(Width, 1);
        var b = Math.Max(Height, 1);
        var af = (float)a;
        var bf = (float)b;
        var cx = (int)Center.X;
        var cy = (int)Center.Y;

        for (var y = -b; y <= b; y++)
        {
            var yn = y / bf;
            var inside = 1f - yn * yn;
            if (inside < 0f)
                continue;
            var xOuter = af * MathF.Sqrt(inside);
            var xLeft = (int)MathF.Ceiling(-xOuter);
            var xRight = (int)MathF.Floor(xOuter);
            for (var x = xLeft; x <= xRight; x++)
            {
                var brightness = EdgeCoverage(x, xOuter);
                if (brightness <= 0f)
                    continue;
                Plot(image, cx + x, cy + y, brightness, targetLocation);
            }
        }
    }

    /// <summary>
    /// Coverage of integer pixel <paramref name="x"/> for a half-width of <paramref name="xOuter"/>.
    /// Interior pixels are opaque; the outermost pixel gets a fractional rim.
    /// </summary>
    private static float EdgeCoverage(int x, float xOuter)
    {
        var ax = Math.Abs(x);
        var inner = ax - 0.5f;
        var outer = ax + 0.5f;
        if (xOuter <= inner)
            return 0f;
        if (xOuter >= outer)
            return 1f;
        return Math.Clamp(xOuter - inner, 0f, 1f);
    }

    private void PlotOutlineNeighborhood(
        Image image,
        int cx,
        int cy,
        int x,
        int y,
        int a,
        int b,
        Numerics.Rectangle targetLocation
    )
    {
        PlotOutlinePoint(image, cx + x, cy + y, cx, cy, a, b, targetLocation);
        PlotOutlinePoint(image, cx - x, cy + y, cx, cy, a, b, targetLocation);
        PlotOutlinePoint(image, cx - x, cy - y, cx, cy, a, b, targetLocation);
        PlotOutlinePoint(image, cx + x, cy - y, cx, cy, a, b, targetLocation);
    }

    private void PlotOutlinePoint(
        Image image,
        int px,
        int py,
        int cx,
        int cy,
        int a,
        int b,
        Numerics.Rectangle targetLocation
    )
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var brightness = OutlineCoverage(px + dx - cx, py + dy - cy, a, b);
                if (brightness <= 0f)
                    continue;
                Plot(image, px + dx, py + dy, brightness, targetLocation);
            }
        }
    }

    /// <summary>
    /// Soft rim coverage from ellipse implicit form (1 on the curve, 0 beyond ~1px).
    /// </summary>
    private static float OutlineCoverage(float x, float y, float a, float b)
    {
        if (a <= 0f || b <= 0f)
            return 0f;
        var f = (x * x) / (a * a) + (y * y) / (b * b);
        if (f <= 0f)
            return 0f;
        var radial = MathF.Sqrt(f);
        var dist = MathF.Abs(radial - 1f) * 0.5f * (a + b);
        return Math.Clamp(1f - dist, 0f, 1f);
    }
}
