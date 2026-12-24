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

/* Stable ABI over libwebp 1.6.x (+ demux). Built by native/build.sh into libchromawebp. */

#include <webp/decode.h>
#include <webp/demux.h>
#include <webp/encode.h>
#include <webp/mux.h>

#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#include "chroma_limits.h"

#if defined(_WIN32)
#define CHROMA_API __declspec(dllexport)
#else
#define CHROMA_API __attribute__((visibility("default")))
#endif

#define CHROMA_OK 0
#define CHROMA_ERR 1
#define CHROMA_ERR_ANIMATION 2
#define CHROMA_ERR_NOMEM 3

CHROMA_API void chroma_webp_free(void* ptr) { free(ptr); }

/* Header-only probe: width/height and frame_count (1 for still). No pixel decode. */
CHROMA_API int chroma_webp_info(
    const uint8_t* data,
    size_t size,
    int* out_width,
    int* out_height,
    int* out_frame_count
)
{
    WebPBitstreamFeatures features;
    if (out_width == NULL || out_height == NULL || out_frame_count == NULL)
        return CHROMA_ERR;
    *out_width = 0;
    *out_height = 0;
    *out_frame_count = 0;
    if (data == NULL || size == 0)
        return CHROMA_ERR;
    if (WebPGetFeatures(data, size, &features) != VP8_STATUS_OK)
        return CHROMA_ERR;
    if (features.width <= 0 || features.height <= 0)
        return CHROMA_ERR;

    if (features.has_animation)
    {
        WebPData webp_data;
        WebPAnimDecoderOptions opts;
        WebPAnimDecoder* decoder;
        WebPAnimInfo info;

        webp_data.bytes = data;
        webp_data.size = size;
        if (!WebPAnimDecoderOptionsInit(&opts))
            return CHROMA_ERR;
        opts.color_mode = MODE_RGBA;
        opts.use_threads = 0;
        decoder = WebPAnimDecoderNew(&webp_data, &opts);
        if (decoder == NULL)
            return CHROMA_ERR;
        if (!WebPAnimDecoderGetInfo(decoder, &info) || info.canvas_width == 0 || info.canvas_height == 0)
        {
            WebPAnimDecoderDelete(decoder);
            return CHROMA_ERR;
        }
        *out_width = (int)info.canvas_width;
        *out_height = (int)info.canvas_height;
        *out_frame_count = (int)info.frame_count;
        WebPAnimDecoderDelete(decoder);
        return CHROMA_OK;
    }

    *out_width = features.width;
    *out_height = features.height;
    *out_frame_count = 1;
    return CHROMA_OK;
}

static int ms_to_centiseconds(int duration_ms)
{
    int cs;
    if (duration_ms <= 0)
        return 0;
    cs = (duration_ms + 5) / 10;
    if (cs > 32767)
        return 32767;
    return cs;
}

CHROMA_API int chroma_webp_decode(
    const uint8_t* data,
    size_t size,
    uint8_t** out_rgba,
    int* out_width,
    int* out_height,
    uint64_t max_pixels,
    uint64_t max_total_pixels,
    int32_t max_frames
)
{
    WebPBitstreamFeatures features;
    int width;
    int height;
    size_t bytes;
    uint8_t* copy;
    uint8_t* decoded;

    chroma_limits_effective(&max_pixels, &max_total_pixels, &max_frames);
    if (out_rgba == NULL || out_width == NULL || out_height == NULL)
        return CHROMA_ERR;
    *out_rgba = NULL;
    *out_width = 0;
    *out_height = 0;
    if (data == NULL || size == 0)
        return CHROMA_ERR;

    if (WebPGetFeatures(data, size, &features) != VP8_STATUS_OK)
        return CHROMA_ERR;
    if (features.width <= 0 || features.height <= 0)
        return CHROMA_ERR;
    if ((uint64_t)features.width * (uint64_t)features.height > max_pixels)
        return CHROMA_ERR;

    if (features.has_animation)
    {
        WebPData webp_data;
        WebPAnimDecoderOptions opts;
        WebPAnimDecoder* decoder;
        WebPAnimInfo info;
        uint8_t* frame;
        int timestamp;

        webp_data.bytes = data;
        webp_data.size = size;
        if (!WebPAnimDecoderOptionsInit(&opts))
            return CHROMA_ERR;
        opts.color_mode = MODE_RGBA;
        opts.use_threads = 0;

        decoder = WebPAnimDecoderNew(&webp_data, &opts);
        if (decoder == NULL)
            return CHROMA_ERR;
        if (!WebPAnimDecoderGetInfo(decoder, &info) || info.canvas_width == 0 || info.canvas_height == 0)
        {
            WebPAnimDecoderDelete(decoder);
            return CHROMA_ERR;
        }
        if (!WebPAnimDecoderGetNext(decoder, &frame, &timestamp) || frame == NULL)
        {
            WebPAnimDecoderDelete(decoder);
            return CHROMA_ERR;
        }

        width = (int)info.canvas_width;
        height = (int)info.canvas_height;
        if ((uint64_t)width * (uint64_t)height > max_pixels)
        {
            WebPAnimDecoderDelete(decoder);
            return CHROMA_ERR;
        }
        bytes = (size_t)width * (size_t)height * 4u;
        copy = (uint8_t*)malloc(bytes);
        if (copy == NULL)
        {
            WebPAnimDecoderDelete(decoder);
            return CHROMA_ERR_NOMEM;
        }
        memcpy(copy, frame, bytes);
        WebPAnimDecoderDelete(decoder);
        *out_rgba = copy;
        *out_width = width;
        *out_height = height;
        return CHROMA_OK;
    }

    /* Decode directly into a malloc buffer (chroma_webp_free uses free). */
    width = features.width;
    height = features.height;
    bytes = (size_t)width * (size_t)height * 4u;
    copy = (uint8_t*)malloc(bytes);
    if (copy == NULL)
        return CHROMA_ERR_NOMEM;
    decoded = WebPDecodeRGBAInto(data, size, copy, bytes, (int)((size_t)width * 4u));
    if (decoded == NULL)
    {
        free(copy);
        return CHROMA_ERR;
    }
    *out_rgba = copy;
    *out_width = width;
    *out_height = height;
    return CHROMA_OK;
}

CHROMA_API int chroma_webp_decode_anim(
    const uint8_t* data,
    size_t size,
    uint8_t** out_rgba,
    int** out_delays_cs,
    int* out_width,
    int* out_height,
    int* out_frame_count,
    int* out_repeat_count,
    uint64_t max_pixels,
    uint64_t max_total_pixels,
    int32_t max_frames
)
{
    WebPData webp_data;
    WebPAnimDecoderOptions opts;
    WebPAnimDecoder* decoder;
    WebPAnimInfo info;
    uint8_t* packed = NULL;
    int* delays = NULL;
    size_t frame_bytes;
    uint32_t i;
    int prev_timestamp = 0;

    chroma_limits_effective(&max_pixels, &max_total_pixels, &max_frames);
    if (
        out_rgba == NULL
        || out_delays_cs == NULL
        || out_width == NULL
        || out_height == NULL
        || out_frame_count == NULL
        || out_repeat_count == NULL
    )
        return CHROMA_ERR;

    *out_rgba = NULL;
    *out_delays_cs = NULL;
    *out_width = 0;
    *out_height = 0;
    *out_frame_count = 0;
    *out_repeat_count = 1;
    if (data == NULL || size == 0)
        return CHROMA_ERR;

    webp_data.bytes = data;
    webp_data.size = size;
    if (!WebPAnimDecoderOptionsInit(&opts))
        return CHROMA_ERR;
    opts.color_mode = MODE_RGBA;
    opts.use_threads = 0;

    decoder = WebPAnimDecoderNew(&webp_data, &opts);
    if (decoder == NULL)
    {
        /* Still WebP: treat as one frame with zero delay. */
        uint8_t* still = NULL;
        int width;
        int height;
        int status = chroma_webp_decode(
            data,
            size,
            &still,
            &width,
            &height,
            max_pixels,
            max_total_pixels,
            max_frames
        );
        if (status != CHROMA_OK)
            return status;
        delays = (int*)malloc(sizeof(int));
        if (delays == NULL)
        {
            free(still);
            return CHROMA_ERR_NOMEM;
        }
        delays[0] = 0;
        *out_rgba = still;
        *out_delays_cs = delays;
        *out_width = width;
        *out_height = height;
        *out_frame_count = 1;
        *out_repeat_count = 1;
        return CHROMA_OK;
    }

    if (!WebPAnimDecoderGetInfo(decoder, &info))
    {
        WebPAnimDecoderDelete(decoder);
        return CHROMA_ERR;
    }
    if (
        info.canvas_width == 0
        || info.canvas_height == 0
        || info.frame_count == 0
        || info.frame_count > (uint32_t)max_frames
        || (uint64_t)info.canvas_width * (uint64_t)info.canvas_height > max_pixels
        || (uint64_t)info.canvas_width
                * (uint64_t)info.canvas_height
                * (uint64_t)info.frame_count
            > max_total_pixels
    )
    {
        WebPAnimDecoderDelete(decoder);
        return CHROMA_ERR;
    }

    frame_bytes = (size_t)info.canvas_width * (size_t)info.canvas_height * 4u;
    packed = (uint8_t*)malloc(frame_bytes * (size_t)info.frame_count);
    delays = (int*)malloc(sizeof(int) * (size_t)info.frame_count);
    if (packed == NULL || delays == NULL)
    {
        free(packed);
        free(delays);
        WebPAnimDecoderDelete(decoder);
        return CHROMA_ERR_NOMEM;
    }

    for (i = 0; i < info.frame_count; i++)
    {
        uint8_t* frame;
        int timestamp;
        if (!WebPAnimDecoderGetNext(decoder, &frame, &timestamp) || frame == NULL)
        {
            free(packed);
            free(delays);
            WebPAnimDecoderDelete(decoder);
            return CHROMA_ERR;
        }
        memcpy(packed + frame_bytes * (size_t)i, frame, frame_bytes);
        delays[i] = ms_to_centiseconds(timestamp - prev_timestamp);
        prev_timestamp = timestamp;
    }

    *out_rgba = packed;
    *out_delays_cs = delays;
    *out_width = (int)info.canvas_width;
    *out_height = (int)info.canvas_height;
    *out_frame_count = (int)info.frame_count;
    /* WebP loop_count matches GIF: 0 = infinite. */
    if (info.loop_count > 65535u)
        *out_repeat_count = 65535;
    else
        *out_repeat_count = (int)info.loop_count;
    WebPAnimDecoderDelete(decoder);
    return CHROMA_OK;
}

CHROMA_API int chroma_webp_encode(
    const uint8_t* rgba,
    int width,
    int height,
    int stride,
    int quality,
    int lossless,
    uint8_t** out_data,
    size_t* out_size,
    uint64_t max_pixels,
    uint64_t max_total_pixels,
    int32_t max_frames
)
{
    uint8_t* encoded = NULL;
    size_t size = 0;
    uint8_t* copy;

    chroma_limits_effective(&max_pixels, &max_total_pixels, &max_frames);
    if (out_data == NULL || out_size == NULL)
        return CHROMA_ERR;
    *out_data = NULL;
    *out_size = 0;
    if (
        rgba == NULL
        || width <= 0
        || height <= 0
        || (size_t)stride < (size_t)width * 4u
        || (uint64_t)width * (uint64_t)height > max_pixels
    )
        return CHROMA_ERR;

    if (quality < 0)
        quality = 0;
    if (quality > 100)
        quality = 100;

    if (lossless)
        size = WebPEncodeLosslessRGBA(rgba, width, height, stride, &encoded);
    else
        size = WebPEncodeRGBA(rgba, width, height, stride, (float)quality, &encoded);

    if (size == 0 || encoded == NULL)
        return CHROMA_ERR;

    copy = (uint8_t*)malloc(size);
    if (copy == NULL)
    {
        WebPFree(encoded);
        return CHROMA_ERR_NOMEM;
    }
    memcpy(copy, encoded, size);
    WebPFree(encoded);
    *out_data = copy;
    *out_size = size;
    return CHROMA_OK;
}

/* Attach EXIF, XMP, and/or ICCP chunks to a still WebP bitstream (WebPMux sets VP8X flags). */
CHROMA_API int chroma_webp_mux_metadata(
    const uint8_t* webp,
    size_t webp_size,
    const uint8_t* exif,
    size_t exif_size,
    const uint8_t* xmp,
    size_t xmp_size,
    const uint8_t* icc,
    size_t icc_size,
    uint8_t** out_data,
    size_t* out_size
)
{
    WebPData bitstream;
    WebPMux* mux;
    WebPData assembled;
    uint8_t* copy;
    int have_exif;
    int have_xmp;
    int have_icc;

    if (out_data == NULL || out_size == NULL)
        return CHROMA_ERR;
    *out_data = NULL;
    *out_size = 0;
    if (webp == NULL || webp_size == 0)
        return CHROMA_ERR;

    have_exif = exif != NULL && exif_size > 0;
    have_xmp = xmp != NULL && xmp_size > 0;
    have_icc = icc != NULL && icc_size > 0;
    if (!have_exif && !have_xmp && !have_icc)
        return CHROMA_ERR;

    bitstream.bytes = webp;
    bitstream.size = webp_size;
    mux = WebPMuxCreate(&bitstream, 1);
    if (mux == NULL)
        return CHROMA_ERR;

    if (have_exif)
    {
        WebPData chunk;
        chunk.bytes = exif;
        chunk.size = exif_size;
        if (WebPMuxSetChunk(mux, "EXIF", &chunk, 1) != WEBP_MUX_OK)
        {
            WebPMuxDelete(mux);
            return CHROMA_ERR;
        }
    }

    if (have_xmp)
    {
        WebPData chunk;
        chunk.bytes = xmp;
        chunk.size = xmp_size;
        if (WebPMuxSetChunk(mux, "XMP ", &chunk, 1) != WEBP_MUX_OK)
        {
            WebPMuxDelete(mux);
            return CHROMA_ERR;
        }
    }

    if (have_icc)
    {
        WebPData chunk;
        chunk.bytes = icc;
        chunk.size = icc_size;
        if (WebPMuxSetChunk(mux, "ICCP", &chunk, 1) != WEBP_MUX_OK)
        {
            WebPMuxDelete(mux);
            return CHROMA_ERR;
        }
    }

    memset(&assembled, 0, sizeof(assembled));
    if (WebPMuxAssemble(mux, &assembled) != WEBP_MUX_OK || assembled.bytes == NULL || assembled.size == 0)
    {
        WebPDataClear(&assembled);
        WebPMuxDelete(mux);
        return CHROMA_ERR;
    }

    copy = (uint8_t*)malloc(assembled.size);
    if (copy == NULL)
    {
        WebPDataClear(&assembled);
        WebPMuxDelete(mux);
        return CHROMA_ERR_NOMEM;
    }
    memcpy(copy, assembled.bytes, assembled.size);
    *out_data = copy;
    *out_size = assembled.size;
    WebPDataClear(&assembled);
    WebPMuxDelete(mux);
    return CHROMA_OK;
}

CHROMA_API int chroma_webp_encode_anim(
    const uint8_t* rgba,
    const int* delays_cs,
    int width,
    int height,
    int frame_count,
    int repeat_count,
    int quality,
    int lossless,
    uint8_t** out_data,
    size_t* out_size,
    uint64_t max_pixels,
    uint64_t max_total_pixels,
    int32_t max_frames
)
{
    WebPAnimEncoderOptions opts;
    WebPAnimEncoder* enc = NULL;
    WebPConfig config;
    WebPData webp;
    uint8_t* copy;
    size_t frame_bytes;
    int stride;
    int timestamp_ms;
    int i;
    int q;

    chroma_limits_effective(&max_pixels, &max_total_pixels, &max_frames);
    if (out_data == NULL || out_size == NULL)
        return CHROMA_ERR;
    *out_data = NULL;
    *out_size = 0;
    memset(&webp, 0, sizeof(webp));
    if (
        rgba == NULL
        || delays_cs == NULL
        || width <= 0
        || height <= 0
        || frame_count <= 0
        || frame_count > max_frames
        || (uint64_t)width * (uint64_t)height > max_pixels
        || (uint64_t)width * (uint64_t)height * (uint64_t)frame_count
            > max_total_pixels
    )
        return CHROMA_ERR;

    q = quality;
    if (q < 0)
        q = 0;
    if (q > 100)
        q = 100;

    if (!WebPAnimEncoderOptionsInit(&opts))
        return CHROMA_ERR;
    /* GIF RepeatCount matches WebP loop_count (0 = infinite). */
    opts.anim_params.loop_count = repeat_count <= 0 ? 0 : repeat_count;

    enc = WebPAnimEncoderNew(width, height, &opts);
    if (enc == NULL)
        return CHROMA_ERR_NOMEM;

    if (!WebPConfigInit(&config))
    {
        WebPAnimEncoderDelete(enc);
        return CHROMA_ERR;
    }
    if (lossless)
    {
        if (!WebPConfigLosslessPreset(&config, 0))
        {
            WebPAnimEncoderDelete(enc);
            return CHROMA_ERR;
        }
    }
    else
    {
        config.lossless = 0;
        config.quality = (float)q;
    }

    stride = (int)((size_t)width * 4u);
    frame_bytes = (size_t)width * (size_t)height * 4u;
    timestamp_ms = 0;
    for (i = 0; i < frame_count; i++)
    {
        WebPPicture pic;
        int delay_cs;
        int delay_ms;

        if (!WebPPictureInit(&pic))
        {
            WebPAnimEncoderDelete(enc);
            return CHROMA_ERR;
        }
        pic.width = width;
        pic.height = height;
        pic.use_argb = 1;
        if (!WebPPictureImportRGBA(&pic, rgba + frame_bytes * (size_t)i, stride))
        {
            WebPPictureFree(&pic);
            WebPAnimEncoderDelete(enc);
            return CHROMA_ERR;
        }
        if (!WebPAnimEncoderAdd(enc, &pic, timestamp_ms, &config))
        {
            WebPPictureFree(&pic);
            WebPAnimEncoderDelete(enc);
            return CHROMA_ERR;
        }
        WebPPictureFree(&pic);

        delay_cs = delays_cs[i] < 0 ? 0 : delays_cs[i];
        delay_ms = delay_cs * 10;
        if (delay_ms <= 0)
            delay_ms = 10;
        timestamp_ms += delay_ms;
    }

    if (!WebPAnimEncoderAdd(enc, NULL, timestamp_ms, &config))
    {
        WebPAnimEncoderDelete(enc);
        return CHROMA_ERR;
    }
    if (!WebPAnimEncoderAssemble(enc, &webp) || webp.bytes == NULL || webp.size == 0)
    {
        WebPDataClear(&webp);
        WebPAnimEncoderDelete(enc);
        return CHROMA_ERR;
    }

    copy = (uint8_t*)malloc(webp.size);
    if (copy == NULL)
    {
        WebPDataClear(&webp);
        WebPAnimEncoderDelete(enc);
        return CHROMA_ERR_NOMEM;
    }
    memcpy(copy, webp.bytes, webp.size);
    *out_data = copy;
    *out_size = webp.size;
    WebPDataClear(&webp);
    WebPAnimEncoderDelete(enc);
    return CHROMA_OK;
}
