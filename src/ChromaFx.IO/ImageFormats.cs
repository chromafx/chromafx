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

using System.Text;
using ChromaFx.Core;
using ChromaFx.Core.Exceptions;
using ChromaFx.IO.Encoders;
using ChromaFx.IO.Formats;
using ChromaFx.IO.Formats.Bmp;
using ChromaFx.IO.Formats.Gif;
using ChromaFx.IO.Formats.Ico;
using ChromaFx.IO.Formats.Jpeg;
using ChromaFx.IO.Formats.Png;
using ChromaFx.IO.Formats.Tga;
using ChromaFx.IO.Formats.Tiff;

namespace ChromaFx.IO;

/// <summary>
/// Global registry of image and animation formats used by <see cref="Image.Load"/> / Save.
/// Decode uses the first registered format that accepts the stream. Encode-by-extension and
/// encode-by-key prefer the last registered match so plugins can override built-ins.
/// </summary>
public static class ImageFormats
{
    private static readonly object Gate = new();
    private static readonly List<IImageFormat> Formats = [];
    private static readonly List<IAnimationFormat> AnimationFormats = [];
    private static bool _builtinsRegistered;

    /// <summary>
    /// Registers an image format (decode/encode). Later registrations are preferred for encode-by-extension ties.
    /// </summary>
    public static void Register(IImageFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);
        EnsureBuiltIns();
        lock (Gate)
        {
            Formats.Add(format);
        }
    }

    /// <summary>
    /// Registers an animation format.
    /// </summary>
    public static void Register(IAnimationFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);
        EnsureBuiltIns();
        lock (Gate)
        {
            AnimationFormats.Add(format);
            if (format is IImageFormat imageFormat && !Formats.Contains(imageFormat))
                Formats.Add(imageFormat);
        }
    }

    /// <summary>
    /// Tries to get the first registered format with the given id.
    /// Encode-by-key uses the last registration.
    /// </summary>
    public static bool TryGetFormat(ImageFormatKey format, out IImageFormat imageFormat)
    {
        EnsureBuiltIns();
        lock (Gate)
        {
            imageFormat = Formats.FirstOrDefault(f => f.Format == format);
            return imageFormat is not null;
        }
    }

    /// <summary>
    /// Snapshot of registered still/image formats (order = registration order).
    /// Plugins that register after builtins appear at the end; encode-by-extension prefers the last match.
    /// </summary>
    public static IReadOnlyList<IImageFormat> Registered
    {
        get
        {
            EnsureBuiltIns();
            lock (Gate)
                return Formats.ToArray();
        }
    }

    /// <summary>
    /// Snapshot of registered animation formats (order = registration order).
    /// </summary>
    public static IReadOnlyList<IAnimationFormat> RegisteredAnimation
    {
        get
        {
            EnsureBuiltIns();
            lock (Gate)
                return AnimationFormats.ToArray();
        }
    }

    /// <summary>
    /// Finds the last registered format that advertises <paramref name="extension"/>
    /// (with or without a leading dot). Returns false when none match.
    /// </summary>
    public static bool TryGetByExtension(string extension, out IImageFormat format)
    {
        format = null!;
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        var ext = extension.StartsWith('.') ? extension : "." + extension;
        EnsureBuiltIns();
        IImageFormat[] snapshot;
        lock (Gate)
            snapshot = Formats.ToArray();

        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            var candidate = snapshot[i];
            if (
                candidate.Extensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase))
                || candidate.CanEncode("x" + ext)
            )
            {
                format = candidate;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when any registered animation format advertises <paramref name="extension"/>.
    /// </summary>
    public static bool SupportsAnimationExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        var ext = extension.StartsWith('.') ? extension : "." + extension;
        EnsureBuiltIns();
        IAnimationFormat[] snapshot;
        lock (Gate)
            snapshot = AnimationFormats.ToArray();

        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            var candidate = snapshot[i];
            if (
                candidate.Extensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase))
                || candidate.CanEncode("x" + ext)
            )
                return true;
        }

        return false;
    }

    /// <summary>
    /// Creates the last-registered still encoder for <paramref name="format"/>.
    /// </summary>
    public static IImageEncoder CreateEncoder(ImageFormatKey format)
    {
        if (TryGetRegisteredImageFormat(format, preferLast: true, out var registered))
            return registered.CreateEncoder();

        throw new UnknownImageFormatException(
            $"Format '{format}' requires a registered plugin encoder (for example ChromaFx.Native)."
        );
    }

    /// <summary>
    /// Creates the last-registered animation encoder for <paramref name="format"/>.
    /// </summary>
    public static IAnimationEncoder CreateAnimationEncoder(ImageFormatKey format)
    {
        if (TryGetRegisteredAnimationFormat(format, preferLast: true, out var registered))
            return registered.CreateAnimationEncoder();

        if (TryGetRegisteredImageFormat(format, preferLast: true, out _))
        {
            throw new UnknownImageFormatException(
                $"Format '{format}' does not support animation encoding."
            );
        }

        throw new UnknownImageFormatException(
            $"Format '{format}' requires a registered plugin encoder (for example ChromaFx.Native)."
        );
    }

    /// <summary>
    /// Ensures built-in BMP/PNG/JPEG/GIF/TIFF/TGA/ICO formats are registered.
    /// </summary>
    public static void EnsureBuiltIns()
    {
        if (_builtinsRegistered)
            return;
        lock (Gate)
        {
            if (_builtinsRegistered)
                return;
            Formats.Add(new BmpFormat());
            Formats.Add(new PngFormat());
            Formats.Add(new JpegFormat());
            var gif = new GifFormat();
            Formats.Add(gif);
            AnimationFormats.Add(gif);
            Formats.Add(new TiffFormat());
            Formats.Add(new TgaFormat());
            Formats.Add(new IcoFormat());
            _builtinsRegistered = true;
        }
    }

    internal static Image Decode(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek)
        {
            using var buffered = BufferStream(stream);
            return Decode(buffered);
        }

        EnsureSeekableInputBytes(stream);
        EnsureBuiltIns();
        IImageFormat[] snapshot;
        lock (Gate)
            snapshot = Formats.ToArray();

        foreach (var format in snapshot)
        {
            if (format.CanDecode(stream))
                return format.Decode(stream) ?? throw new ImageException("Decoder returned null.");
        }

        throw new UnknownImageFormatException("No registered format can decode the stream.");
    }

    internal static Animation DecodeAnimation(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek)
        {
            using var buffered = BufferStream(stream);
            return DecodeAnimation(buffered);
        }

        EnsureSeekableInputBytes(stream);
        EnsureBuiltIns();
        IAnimationFormat[] snapshot;
        lock (Gate)
            snapshot = AnimationFormats.ToArray();

        foreach (var format in snapshot)
        {
            if (format.CanDecode(stream))
                return format.DecodeAnimation(stream)
                    ?? throw new ImageException("Animation decoder returned null.");
        }

        throw new UnknownImageFormatException(
            "No registered animation format can decode the stream."
        );
    }

    private static void EnsureSeekableInputBytes(Stream stream)
    {
        var remaining = stream.Length - stream.Position;
        if (remaining < 0)
            throw new ImageException("Image stream position is invalid.");
        DecodeLimits.Current.EnsureInputBytes(remaining);
    }

    private static MemoryStream BufferStream(Stream stream) => StreamInput.BufferSeekable(stream);

    internal static void Encode(string fileName, Image image)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(image);
        var format = ResolveImageEncoder(fileName);
        EncodeToFileAtomically(fileName, stream => Encode(stream, image, format));
    }

    internal static void Encode(string fileName, Animation animation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(animation);
        if (TryResolveAnimationEncoder(fileName, out var format))
        {
            EncodeToFileAtomically(fileName, stream => Encode(stream, animation, format));
            return;
        }

        // Fall back to first frame as a still image (may still throw if extension is unknown).
        if (animation.Count == 0)
            throw new ArgumentException("Animation contains no frames.", nameof(animation));
        Encode(fileName, animation[0]);
    }

    /// <summary>
    /// Encodes into a temp file then atomically replaces <paramref name="fileName"/>.
    /// </summary>
    internal static void EncodeToFileAtomically(string fileName, Action<Stream> encode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(encode);
        new FileInfo(fileName).Directory?.Create();
        var tempPath = fileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (
                var stream = new FileStream(
                    tempPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 65536,
                    FileOptions.SequentialScan
                )
            )
            {
                encode(stream);
            }

            File.Move(tempPath, fileName, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Best-effort cleanup.
                }
            }
        }
    }

    /// <summary>
    /// Encodes by file-name extension into an open stream (used by SaveAsync).
    /// </summary>
    internal static void Encode(Stream stream, Image image, string fileNameForExtension)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(image);
        Encode(stream, image, ResolveImageEncoder(fileNameForExtension));
    }

    /// <summary>
    /// Encodes by file-name extension into an open stream (used by SaveAsync).
    /// </summary>
    internal static void Encode(Stream stream, Animation animation, string fileNameForExtension)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(animation);
        if (TryResolveAnimationEncoder(fileNameForExtension, out var format))
        {
            Encode(stream, animation, format);
            return;
        }

        // Fall back to first frame as a still image.
        if (animation.Count == 0)
            throw new ArgumentException("Animation contains no frames.", nameof(animation));
        Encode(stream, animation[0], fileNameForExtension);
    }

    private static IImageFormat ResolveImageEncoder(string fileNameForExtension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileNameForExtension);
        EnsureBuiltIns();
        IImageFormat[] snapshot;
        lock (Gate)
            snapshot = Formats.ToArray();

        // Prefer last registered match so extensions can override built-ins.
        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            if (snapshot[i].CanEncode(fileNameForExtension))
                return snapshot[i];
        }

        throw new UnknownImageFormatException(
            $"No registered format can encode '{fileNameForExtension}'."
        );
    }

    private static bool TryResolveAnimationEncoder(
        string fileNameForExtension,
        out IAnimationFormat format
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileNameForExtension);
        EnsureBuiltIns();
        IAnimationFormat[] snapshot;
        lock (Gate)
            snapshot = AnimationFormats.ToArray();

        // Prefer last registered match so extensions can override built-ins (same as images).
        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            if (!snapshot[i].CanEncode(fileNameForExtension))
                continue;
            format = snapshot[i];
            return true;
        }

        format = null!;
        return false;
    }

    private static void Encode(Stream stream, Image image, IImageFormat format)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        format.Encode(writer, image);
    }

    private static void Encode(Stream stream, Animation animation, IAnimationFormat format)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        format.Encode(writer, animation);
    }

    internal static void Encode(Stream stream, Image image, IImageEncoder encoder)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(encoder);
        encoder.Encode(stream, image);
    }

    internal static void Encode(Stream stream, Animation animation, IAnimationEncoder encoder)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(animation);
        ArgumentNullException.ThrowIfNull(encoder);
        encoder.Encode(stream, animation);
    }

    internal static void Encode(Stream stream, Image image, ImageFormatKey format)
    {
        var encoder = CreateEncoder(format);
        Encode(stream, image, encoder);
    }

    internal static void Encode(Stream stream, Animation animation, ImageFormatKey format)
    {
        var encoder = CreateAnimationEncoder(format);
        Encode(stream, animation, encoder);
    }

    private static bool TryGetRegisteredImageFormat(
        ImageFormatKey format,
        bool preferLast,
        out IImageFormat imageFormat
    )
    {
        EnsureBuiltIns();
        lock (Gate)
        {
            if (preferLast)
            {
                for (var i = Formats.Count - 1; i >= 0; i--)
                {
                    if (Formats[i].Format != format)
                        continue;
                    imageFormat = Formats[i];
                    return true;
                }

                imageFormat = null!;
                return false;
            }

            imageFormat = Formats.FirstOrDefault(f => f.Format == format)!;
            return imageFormat is not null;
        }
    }

    private static bool TryGetRegisteredAnimationFormat(
        ImageFormatKey format,
        bool preferLast,
        out IAnimationFormat animationFormat
    )
    {
        EnsureBuiltIns();
        lock (Gate)
        {
            if (preferLast)
            {
                for (var i = AnimationFormats.Count - 1; i >= 0; i--)
                {
                    if (AnimationFormats[i].Format != format)
                        continue;
                    animationFormat = AnimationFormats[i];
                    return true;
                }

                animationFormat = null!;
                return false;
            }

            animationFormat = AnimationFormats.FirstOrDefault(f => f.Format == format)!;
            return animationFormat is not null;
        }
    }
}
