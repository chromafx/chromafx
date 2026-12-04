using System.Numerics;
using ChromaFx.Core;

namespace ChromaFx.Processing.Numerics;

/// <summary>
/// Rectangle describing an axis-aligned region in image coordinates.
/// </summary>
/// <remarks>
/// Prefer the <c>(x, y, width, height)</c> constructor: <c>x</c>/<c>y</c> are the top-left corner
/// in pixel space (y increases downward), matching typical image layouts.
/// <see cref="Left"/>/<see cref="Right"/>/<see cref="Width"/>/<see cref="Height"/> follow that box;
/// <see cref="MinY"/>/<see cref="MaxY"/> map to the stored Vector4 corners used by filters:
/// <see cref="MinY"/> is the smaller y (top edge on screen, inclusive) and <see cref="MaxY"/> is the
/// larger y (bottom edge on screen, exclusive upper bound).
/// </remarks>
/// <param name="value">The value.</param>
public struct Rectangle(Vector4 value) : IEquatable<Rectangle>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Rectangle"/> struct.
    /// </summary>
    /// <param name="x">Left edge (inclusive).</param>
    /// <param name="y">Top edge (inclusive); y increases downward.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    public Rectangle(int x, int y, int width, int height)
        : this(new Vector4(x, y, x + width, y + height)) { }

    /// <summary>
    /// Gets the minimum y (inclusive; y increases downward).
    /// </summary>
    /// <value>The smaller y coordinate.</value>
    public readonly int MinY => (int)Data.Y;

    /// <summary>
    /// Gets the center.
    /// </summary>
    /// <value>The center.</value>
    public readonly Vector2 Center => new((Left + Right) >> 1, (MinY + MaxY) >> 1);

    /// <summary>
    /// Gets the height.
    /// </summary>
    /// <value>The height.</value>
    public readonly int Height => (int)(Data.W - Data.Y);

    /// <summary>
    /// Gets the left.
    /// </summary>
    /// <value>The left.</value>
    public readonly int Left => (int)Data.X;

    /// <summary>
    /// Gets the right.
    /// </summary>
    /// <value>The right.</value>
    public readonly int Right => (int)Data.Z;

    /// <summary>
    /// Gets the maximum y (exclusive upper bound; y increases downward).
    /// </summary>
    /// <value>The larger y coordinate.</value>
    public readonly int MaxY => (int)Data.W;

    /// <summary>
    /// Gets the width.
    /// </summary>
    /// <value>The width.</value>
    public readonly int Width => (int)(Data.Z - Data.X);

    /// <summary>
    /// Gets or sets the data.
    /// </summary>
    /// <value>The data.</value>
    private Vector4 Data { get; set; } = value;

    /// <summary>
    /// Implements the operator !=.
    /// </summary>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns>The result of the operator.</returns>
    public static bool operator !=(Rectangle left, Rectangle right)
    {
        return !(left == right);
    }

    /// <summary>
    /// Implements the operator ==.
    /// </summary>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns>The result of the operator.</returns>
    public static bool operator ==(Rectangle left, Rectangle right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Clamps based on the specified image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <returns>A new clamped rectangle; this instance is unchanged.</returns>
    public readonly Rectangle Clamp(Image image)
    {
        return new Rectangle(
            new Vector4(
                Data.X < 0 ? 0 : Data.X,
                Data.Y < 0 ? 0 : Data.Y,
                Data.Z > image.Width ? image.Width : Data.Z,
                Data.W > image.Height ? image.Height : Data.W
            )
        );
    }

    /// <summary>
    /// Clamps based on the specified Rectangle.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <returns>A new clamped rectangle; this instance is unchanged.</returns>
    public readonly Rectangle Clamp(Rectangle image)
    {
        return new Rectangle(
            new Vector4(
                Data.X < image.Left ? image.Left : Data.X,
                Data.Y < image.MinY ? image.MinY : Data.Y,
                Data.Z > image.Right ? image.Right : Data.Z,
                Data.W > image.MaxY ? image.MaxY : Data.W
            )
        );
    }

    /// <summary>
    /// Determines whether [contains] [the specified x and y coordinate].
    /// </summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>True if it does, false otherwise</returns>
    public readonly bool Contains(int x, int y)
    {
        return Left <= x && Right > x && MaxY > y && MinY <= y;
    }

    /// <summary>
    /// Indicates whether the current object is equal to another object of the same type.
    /// </summary>
    /// <param name="other">An object to compare with this object.</param>
    /// <returns>
    /// true if the current object is equal to the <paramref name="other"/> parameter; otherwise, false.
    /// </returns>
    public readonly bool Equals(Rectangle other)
    {
        return other.Data == Data;
    }

    /// <summary>
    /// Determines whether the specified <see cref="object"/>, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="object"/> to compare with this instance.</param>
    /// <returns>
    /// <c>true</c> if the specified <see cref="object"/> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    public override readonly bool Equals(object obj)
    {
        return obj is Rectangle rectangle && Equals(rectangle);
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures
    /// like a hash table.
    /// </returns>
    public override readonly int GetHashCode()
    {
        return Data.GetHashCode();
    }

    /// <summary>
    /// Returns a <see cref="string"/> that represents this instance.
    /// </summary>
    /// <returns>A <see cref="string"/> that represents this instance.</returns>
    public override readonly string ToString()
    {
        return $"{{ {Data.X}, {Data.Y}, {Data.Z}, {Data.W} }}";
    }
}
