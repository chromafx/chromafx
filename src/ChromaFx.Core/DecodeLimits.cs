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

using ChromaFx.Core.Exceptions;

namespace ChromaFx.Core;

/// <summary>
/// Bounds applied while decoding untrusted image bytes. Use <see cref="Push"/> (or
/// <see cref="Image.Load(string, DecodeLimits)"/> overloads) for a per-call override;
/// otherwise codecs use <see cref="Default"/>.
/// <para><c>new DecodeLimits()</c> starts from <see cref="SafeDefault"/>; use <see cref="With"/> to derive modified copies.</para>
/// </summary>
public sealed class DecodeLimits
{
    private static readonly AsyncLocal<DecodeLimits> Ambient = new();
    private static DecodeLimits _default;

    private const long DefaultMaxPixels = 32_000_000;
    private const long DefaultMaxTotalPixels = 128_000_000;
    private const long DefaultMaxInputBytes = 256L * 1024 * 1024;
    private const int DefaultMaxChunkBytes = 16 * 1024 * 1024;
    private const int DefaultMaxFrames = 10_000;
    private const int DefaultMaxJpegScans = 256;

    /// <summary>
    /// Safe defaults used as the initial <see cref="Default"/>: 32M pixels per frame,
    /// 128M total animation pixels, 256 MiB input, 16 MiB chunks, 10_000 frames.
    /// </summary>
    public static DecodeLimits SafeDefault { get; } =
        new()
        {
            MaxPixels = DefaultMaxPixels,
            MaxTotalPixels = DefaultMaxTotalPixels,
            MaxWidth = 0,
            MaxHeight = 0,
            MaxInputBytes = DefaultMaxInputBytes,
            MaxChunkBytes = DefaultMaxChunkBytes,
            MaxFrames = DefaultMaxFrames,
            MaxJpegScans = DefaultMaxJpegScans,
        };

    /// <summary>
    /// Process-wide limits when no ambient <see cref="Push"/> is active.
    /// </summary>
    public static DecodeLimits Default
    {
        get => _default ??= SafeDefault;
        set => _default = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Limits for the current call stack / async flow (<see cref="Push"/>), else <see cref="Default"/>.
    /// </summary>
    public static DecodeLimits Current => Ambient.Value ?? Default;

    /// <summary>Maximum width×height (and per-tile / per-frame canvas) allowed.</summary>
    public long MaxPixels { get; init; } = DefaultMaxPixels;

    /// <summary>
    /// Maximum sum of frame canvases (width×height×frameCount) for animations.
    /// </summary>
    public long MaxTotalPixels { get; init; } = DefaultMaxTotalPixels;

    /// <summary>Optional max width; 0 means no separate width cap.</summary>
    public int MaxWidth { get; init; }

    /// <summary>Optional max height; 0 means no separate height cap.</summary>
    public int MaxHeight { get; init; }

    /// <summary>Maximum bytes read when buffering a stream or loading from memory/path.</summary>
    public long MaxInputBytes { get; init; } = DefaultMaxInputBytes;

    /// <summary>Maximum single chunk / header blob allocation (e.g. PNG chunk length).</summary>
    public int MaxChunkBytes { get; init; } = DefaultMaxChunkBytes;

    /// <summary>Maximum animation frames.</summary>
    public int MaxFrames { get; init; } = DefaultMaxFrames;

    /// <summary>Maximum JPEG SOS (scan) segments per image.</summary>
    public int MaxJpegScans { get; init; } = DefaultMaxJpegScans;

    /// <summary>
    /// Returns a copy of these limits with any non-null arguments overridden.
    /// </summary>
    public DecodeLimits With(
        long? maxPixels = null,
        long? maxTotalPixels = null,
        int? maxWidth = null,
        int? maxHeight = null,
        long? maxInputBytes = null,
        int? maxChunkBytes = null,
        int? maxFrames = null,
        int? maxJpegScans = null
    ) =>
        new()
        {
            MaxPixels = maxPixels ?? MaxPixels,
            MaxTotalPixels = maxTotalPixels ?? MaxTotalPixels,
            MaxWidth = maxWidth ?? MaxWidth,
            MaxHeight = maxHeight ?? MaxHeight,
            MaxInputBytes = maxInputBytes ?? MaxInputBytes,
            MaxChunkBytes = maxChunkBytes ?? MaxChunkBytes,
            MaxFrames = maxFrames ?? MaxFrames,
            MaxJpegScans = maxJpegScans ?? MaxJpegScans,
        };

    /// <summary>
    /// Sets ambient limits for the duration of the returned scope (async-flow aware).
    /// </summary>
    public static IDisposable Push(DecodeLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        var previous = Ambient.Value;
        Ambient.Value = limits;
        return new PopScope(previous);
    }

    /// <summary>
    /// Codec / host enforcement: throws <see cref="ImageException"/> when dimensions exceed these limits.
    /// Typical apps use <see cref="Push"/> or <c>Load(..., limits)</c> instead of calling this directly.
    /// </summary>
    internal void EnsureDimensions(int width, int height, string formatName = "Image")
    {
        if (width <= 0 || height <= 0)
            throw new ImageException($"{formatName} dimensions must be positive.");
        if (MaxWidth > 0 && width > MaxWidth)
            throw new ImageException($"{formatName} width {width} exceeds MaxWidth {MaxWidth}.");
        if (MaxHeight > 0 && height > MaxHeight)
            throw new ImageException($"{formatName} height {height} exceeds MaxHeight {MaxHeight}.");
        if ((long)width * height > MaxPixels)
            throw new ImageException(
                $"{formatName} size {width}×{height} exceeds MaxPixels {MaxPixels}."
            );
    }

    /// <summary>
    /// Codec / host enforcement: throws when <paramref name="byteCount"/> exceeds <see cref="MaxChunkBytes"/>.
    /// </summary>
    internal void EnsureChunkBytes(long byteCount, string what = "Chunk")
    {
        if (byteCount < 0 || byteCount > MaxChunkBytes)
            throw new ImageException($"{what} size {byteCount} exceeds MaxChunkBytes {MaxChunkBytes}.");
    }

    /// <summary>
    /// Codec / host enforcement: throws when <paramref name="byteCount"/> exceeds <see cref="MaxInputBytes"/>.
    /// </summary>
    internal void EnsureInputBytes(long byteCount, string what = "Input")
    {
        if (byteCount < 0 || byteCount > MaxInputBytes)
            throw new ImageException($"{what} size {byteCount} exceeds MaxInputBytes {MaxInputBytes}.");
    }

    /// <summary>
    /// Codec / host enforcement: throws when <paramref name="frameCount"/> exceeds <see cref="MaxFrames"/>.
    /// </summary>
    internal void EnsureFrameCount(int frameCount, string formatName = "Animation")
    {
        if (frameCount < 0 || frameCount > MaxFrames)
            throw new ImageException(
                $"{formatName} frame count {frameCount} exceeds MaxFrames {MaxFrames}."
            );
    }

    /// <summary>
    /// Codec / host enforcement: throws when canvas×frames exceeds <see cref="MaxTotalPixels"/>.
    /// </summary>
    internal void EnsureAnimationBudget(int width, int height, int frameCount, string formatName = "Animation")
    {
        EnsureDimensions(width, height, formatName);
        EnsureFrameCount(frameCount, formatName);
        long total = (long)width * height * frameCount;
        if (total > MaxTotalPixels)
            throw new ImageException(
                $"{formatName} total pixels {total} exceeds MaxTotalPixels {MaxTotalPixels}."
            );
    }

    private sealed class PopScope(DecodeLimits previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Ambient.Value = previous;
        }
    }
}
