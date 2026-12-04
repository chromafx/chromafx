using ChromaFx.Core.Colors;

namespace ChromaFx.Processing.Numerics;

/// <summary>
/// Contains distance related utilities
/// </summary>
internal static class Distance
{
    /// <summary>
    /// Gets the Euclidean distance between two colors
    /// </summary>
    /// <param name="color1">The color1.</param>
    /// <param name="color2">The color2.</param>
    /// <returns>The distance between the colors</returns>
    public static double Euclidean(Color color1, Color color2) =>
        Math.Sqrt(EuclideanSquared(color1, color2));

    /// <summary>
    /// Squared Euclidean distance (same ordering as <see cref="Euclidean"/> without <c>Sqrt</c>).
    /// </summary>
    public static double EuclideanSquared(Color color1, Color color2)
    {
        var red = color1.R - color2.R;
        var green = color1.G - color2.G;
        var blue = color1.B - color2.B;
        var alpha = color1.A - color2.A;
        return red * red + green * green + blue * blue + alpha * alpha;
    }
}
