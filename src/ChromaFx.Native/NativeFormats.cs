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
using ChromaFx.IO;
using ChromaFx.IO.Formats;
using ChromaFx.Native.Codecs;
using ChromaFx.Native.Encoders;

namespace ChromaFx.Native;

/// <summary>
/// Ids for the codecs shipped by ChromaFx.Native.
/// Referencing this package registers the codecs (still and animated).
/// </summary>
public static class NativeFormats
{
    private static readonly Lock ProbeGate = new();
    private static bool _probed;
    private static bool _available;
    private static string _detail = "Native codecs not probed";

    /// <summary>
    /// WebP (still and animated).
    /// </summary>
    public static readonly ImageFormatKey WebP = new("webp");

    /// <summary>
    /// AVIF (still and animated).
    /// </summary>
    public static readonly ImageFormatKey Avif = new("avif");

    /// <summary>
    /// JPEG XL (still and animated).
    /// </summary>
    public static readonly ImageFormatKey Jxl = new("jxl");

    /// <summary>
    /// Ensures format registration and the native library DLL resolver are installed.
    /// Safe to call more than once; ModuleInitializer already registers formats on first load.
    /// </summary>
    public static void EnsureRegistered()
    {
        // Touch keys so the assembly (and ModuleInitializer) load even if only this method is called.
        _ = WebP;
        _ = Avif;
        _ = Jxl;
        ImageFormats.EnsureBuiltIns();
        NativeLibraryLoader.EnsureRegistered();
    }

    /// <summary>
    /// Whether the last <see cref="TryProbe"/> found working RID native binaries.
    /// Calls <see cref="TryProbe"/> on first access.
    /// </summary>
    public static bool IsAvailable
    {
        get
        {
            TryProbe(out _);
            return _available;
        }
    }

    /// <summary>
    /// Human-readable result of the last probe (or a not-probed message).
    /// </summary>
    public static string Detail
    {
        get
        {
            TryProbe(out _);
            return _detail;
        }
    }

    /// <summary>
    /// Registers formats, then smoke-tests a 1×1 lossless WebP encode/decode.
    /// Caches the result; subsequent calls return the cached status.
    /// </summary>
    /// <param name="detail">Ready message or a short failure hint (e.g. run <c>native/build.sh</c>).</param>
    /// <returns><see langword="true"/> when native WebP round-trip succeeded.</returns>
    public static bool TryProbe(out string detail)
    {
        if (_probed)
        {
            detail = _detail;
            return _available;
        }

        lock (ProbeGate)
        {
            if (_probed)
            {
                detail = _detail;
                return _available;
            }

            try
            {
                EnsureRegistered();

                var img = new Image(1, 1);
                using var ms = new MemoryStream();
                img.Save(ms, new WebPEncoder { Lossless = true });
                if (ms.Length < 12)
                    throw new InvalidOperationException("WebP encode produced an empty buffer.");

                ms.Position = 0;
                _ = Image.Load(ms);

                _available = true;
                _detail = "Native WebP / AVIF / JPEG XL ready";
            }
            catch (Exception ex)
            {
                _available = false;
                _detail =
                    "Native codecs unavailable — run chromafx/native/build.sh (local) or use a NuGet build with RID assets. "
                    + ex.Message;
            }

            _probed = true;
            detail = _detail;
            return _available;
        }
    }
}
