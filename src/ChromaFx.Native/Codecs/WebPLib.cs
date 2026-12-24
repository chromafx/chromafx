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

using System.Runtime.InteropServices;

namespace ChromaFx.Native.Codecs;

internal static unsafe partial class WebPLib
{
    private const string Lib = "chromawebp";

    internal const int Ok = 0;

    [LibraryImport(Lib, EntryPoint = "chroma_webp_info")]
    internal static partial int Info(
        byte* data,
        nuint size,
        int* width,
        int* height,
        int* frameCount
    );

    [LibraryImport(Lib, EntryPoint = "chroma_webp_decode")]
    internal static partial int Decode(
        byte* data,
        nuint size,
        byte** rgba,
        int* width,
        int* height,
        ulong maxPixels,
        ulong maxTotalPixels,
        int maxFrames
    );

    [LibraryImport(Lib, EntryPoint = "chroma_webp_decode_anim")]
    internal static partial int DecodeAnim(
        byte* data,
        nuint size,
        byte** rgba,
        int** delaysCs,
        int* width,
        int* height,
        int* frameCount,
        int* repeatCount,
        ulong maxPixels,
        ulong maxTotalPixels,
        int maxFrames
    );

    [LibraryImport(Lib, EntryPoint = "chroma_webp_encode")]
    internal static partial int Encode(
        byte* rgba,
        int width,
        int height,
        int stride,
        int quality,
        int lossless,
        byte** output,
        nuint* outputSize,
        ulong maxPixels,
        ulong maxTotalPixels,
        int maxFrames
    );

    [LibraryImport(Lib, EntryPoint = "chroma_webp_encode_anim")]
    internal static partial int EncodeAnim(
        byte* rgba,
        int* delaysCs,
        int width,
        int height,
        int frameCount,
        int repeatCount,
        int quality,
        int lossless,
        byte** output,
        nuint* outputSize,
        ulong maxPixels,
        ulong maxTotalPixels,
        int maxFrames
    );

    [LibraryImport(Lib, EntryPoint = "chroma_webp_mux_metadata")]
    internal static partial int MuxMetadata(
        byte* webp,
        nuint webpSize,
        byte* exif,
        nuint exifSize,
        byte* xmp,
        nuint xmpSize,
        byte* icc,
        nuint iccSize,
        byte** output,
        nuint* outputSize
    );

    [LibraryImport(Lib, EntryPoint = "chroma_webp_free")]
    internal static partial void Free(void* pointer);
}
