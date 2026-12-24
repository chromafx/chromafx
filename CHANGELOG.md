# Changelog

All notable changes to ChromaFx are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html)
(0.x may still include breaking API changes).

## [Unreleased]

### Added
- **Core:** `Oklab` / `Oklch` color spaces in `ChromaFx.Core.Colors` (implicit conversions to/from sRGB `Color`, following the `CieLab`/`Cielch` pattern); `ImageMetadata.IccProfile` (opaque ICC profile bytes, cloned like `Exif`). Pixels are now documented as sRGB-encoded (IEC 61966-2-1, D65) by contract — the assumption `Xyz`/`ColorDifference`/`Srgb` already made.
- **IO:** ICC profiles that survive decode (LUT-based, CMYK) are preserved and re-embedded on still-image round-trips — PNG `iCCP`, JPEG APP2 `ICC_PROFILE` (chunk-sequenced above 64 KB), TIFF tag 34675, WebP `ICCP` (Native mux extended).
- **Processing — lighting and masks:** `Spotlight` (soft pool of light with falloff and hot-zone desaturation; `autoCenter`); `Mask` (`Radial` / `Linear` / `Luma` / `FromImage`, `Invert()`) with `MaskedFilter` and fluent `Apply(filter, mask, amount)`; `ImageAnalysis.EstimateSubject` (saliency-weighted subject center + `Confidence`, optional `skinBoost`) in `ChromaFx.Processing.Analysis`. Positions are normalized and radii use short-side units.
- **Processing — print textures:** seeded, size-independent `DustAndScratches`, `PaperTexture`, and `Toner` (photocopy look), with fluent helpers.
- **Processing — drawing:** `DrawSevenSegment` (LCD readout with skew and glow; `Measure`) and `BitmapFonts` — bundled public-domain `Classic8x8` ASCII font and `SevenSegment(height)` for `DrawText` (attribution in `NOTICE`).
- **Samples:** `AnalogFinish` (flash, focus, print, and photocopy finishes with a seven-segment date stamp) and `FormatInspector` (format sniffing, EXIF/XMP/ICC report, and round-trip through every registered codec).
- **All packages:** `IsTrimmable` / `IsAotCompatible` set; the Core→IO loader bootstrap roots the IO module initializer for the trimmer via `DynamicDependency` (no more unannotated reflection), and the Native loader probes `AppContext.BaseDirectory` instead of `Assembly.Location` (IL3000). Verified by the `tests/ChromaFx.SmokeAot` trimmed/NativeAOT publish gate in CI.

### Changed
- **Decode color semantics:** a matrix/TRC RGB ICC profile (e.g. Adobe RGB, Display P3) is now converted to sRGB on decode — Bradford D50→D65 adaptation, per-channel TRC decode, gamut-clamped sRGB encode — and the profile is cleared afterwards so encodes are not double-tagged. sRGB/no-profile images are byte-identical to before. LUT-based, CMYK, and malformed profiles pass through untouched (pixels + profile) pending full color management.
- **Breaking — new `ChromaFx.TextArt` package:** terminal and HTML text-art rendering moved out of `ChromaFx.Processing` into the opt-in `ChromaFx.TextArt` package (not in the `ChromaFx` meta-package). Namespaces changed: `ChromaFx.Processing.Terminal` → `ChromaFx.TextArt.Terminal`, `ChromaFx.Processing.HtmlArt` → `ChromaFx.TextArt.Html`. Add a `ChromaFx.TextArt` package reference to restore `ToAsciiArt` / `ToAnsiArt` / `ToHtmlArt` / Sixel / Kitty / iTerm2 APIs. No behavior change.

### Removed
- **Breaking:** the obsolete quantizer `Strength` property (Processing `Quantize`; Retro `WebSafeQuantize`, `CgaQuantize`, `EgaQuantize`, `VgaQuantize`, `BadWebScale`). Use `DitherStrength`.
- **Breaking:** fluent `CropAspect` is renamed `CropToAspect`, the name the 0.8.2 notes and docs already used.


## [0.8.2] — 2026-12-21

Additive release: API ergonomics plus dithering, text, blend, YCbCr, gradient, tone, distortion, and noise filters. Defaults reproduce 0.8.1 output; the only source-visible change is the `Strength` → `DitherStrength` obsoletion. **0.9.0** (or `1.0.0-rc`) remains the API freeze.

### Added
- **Core:** `DecodeLimits.With(...)` copy helper; `ImageSimilarity.MeanAbsDiff` and `AssertSimilar`; `OrderedDitherMethod.Bayer2x2` and `BlueNoise` (16×16 threshold table).
- **IO:** `ImageFormats.Registered` / `RegisteredAnimation`, `TryGetByExtension`, `SupportsAnimationExtension`, and public `CreateEncoder` / `CreateAnimationEncoder`. `IImageFormat.Extensions` for catalog consumers.
- **Native:** `NativeFormats.EnsureRegistered`, `TryProbe` / `IsAvailable` / `Detail` (cached WebP smoke probe).
- **Processing — API ergonomics:** `Resize.FitWithin` / `FitWithinMaxEdge`; fluent `ResizeFit` / `ResizeFitMaxEdge`, `ResizeCover`, `ResizePad`, and `CropToAspect`; fluent `DrawImage` (destination blend placement); `Mix(filter, amount)` / `Apply(filter, amount)` blending; `IFilterInfo` (`ChangesSize`, `IsDeterministic`, `UsesSeed`) on built-in filters; cancellable `Mutate` / `Clone` overloads (`CancellationToken`); seeded `Noise` / `Jitter` (`int? seed = null`); `Kodachrome` `strength`; `Vignette` `innerRadius` and `centerX` / `centerY` (also on the fluent helpers).
- **Processing — quantize & text:** fixed-palette `Quantize(IReadOnlyList<Color>, …)` with optional CIELAB matching (`useLab`) and `serpentine` error diffusion; `DitherMethod` additions (`Atkinson`, `JarvisJudiceNinke`, `Stucki`, `Sierra`, `SierraLite`); `BitmapFont` (BDF + grid atlas loaders) and `DrawText`.
- **Processing — blend & YCbCr:** `BlendMode` additions (`Lighten`, `Darken`, `Add`, `ColorDodge`, `ColorBurn`, `HardLight`, `Difference`, `Color`, `Luminosity`) and `BlendOverlaySizing` (`Stretch`, `Fit`, `Cover`); `ChromaBleed`, `ChromaNoise`, `LumaSharpen`, `ChromaSubsample`.
- **Processing — gradients:** `ColorGradient` / `GradientStop`, `LinearGradient`, `RadialGradient`, `GradientMap`.
- **Processing — tone:** `ChannelCurves` (master + per-channel), `Lut3D` (`.cube` loader via `Lut3D.FromCube`, tetrahedral interpolation, sizes 2–65; fluent `Lut3D(lut, amount)`), `Exposure` (stops in linear light, optional `softClipKnee`), `SoftClip`.
- **Processing — geometry:** `LensDistortion` (barrel / pincushion), `RowShift` (sine + seeded jitter scanline shift), `DisplacementMap` (R/G-driven offsets).
- **Processing — smoothing & noise:** `Bilateral` (edge-preserving), seeded `SaltAndPepper`, seeded luma-weighted `LumaNoise`.
- **Retro:** `CcdBloom` soft `knee` and `relativeRadius`; `RetroMode` `aspectMode` (default `Stretch`); both exposed on the fluent helpers. `Palettes` static catalog (`Ansi16`, `Win16`, `Mac16`, `Cga16`, `Green4`, `Mono2`, `WebSafe216`).

### Changed
- **Quantizers (Processing `Quantize`; Retro `WebSafeQuantize`, `CgaQuantize`, `EgaQuantize`, `VgaQuantize`, `BadWebScale`):** added `DitherStrength` property; `Strength` is now `[Obsolete]` (ctor parameter name kept for named-argument callers).
- **Retro `Crt`:** barrel warp now shares the Processing `LensDistortion` implementation (output unchanged).

### Fixed
- **JPEG:** progressive decode caps coefficient blocks per component rather than across the whole image, fixing >~10.7 MP progressive JPEGs.

## [0.8.1] — 2026-12-10

Late break-batch items that landed after the `v0.8.0` tag (JPEG 4:2:0 default, sigma `GaussianBlur`, Flip/Resize output fixes) plus dogfood fixes from the new samples. 0.8.x may still break; **0.9.0** (or `1.0.0-rc`) is the API freeze.

### Added
- **JPEG:** `JpegEncoder.Subsample` (`JpegChromaSubsample.Ratio420` / `Ratio444`).
- **Benchmarks:** opt-in `tests/ChromaFx.Benchmarks.Compare` vs ImageSharp (Resize NN/Bilinear/Bicubic/Lanczos3, Flip H/V, Invert, Grayscale BT.709, Hue, OilPaint, JPEG/PNG encode+decode, BoxBlur, GaussianBlur).
- **Samples:** `samples/RetroPipeline` — photo → fit 320×240 → EGA Adaptive16 → Hq2x, with inline Kitty / iTerm2 / Sixel preview.
- **Samples:** `samples/SpriteAnimator` — RotSprite / CleanEdge / affine spin → looping GIF, 1× sprite sheet, lossless animated WebP.

### Changed
- **Breaking:** JPEG encode defaults to **4:2:0** chroma (`JpegEncoder.Subsample` / `File.Write`). Opt into `JpegChromaSubsample.Ratio444` for prior no-subsample behavior. Re-encoded byte streams differ.
- **JPEG encode:** return pooled emit buffer; share standard Huffman encode LUTs; cache scaled DQT by quality; 4:2:0 MCU uses one fused RGB→YCbCr pass (alloc/CPU hygiene).
- **Breaking:** `GaussianBlur` is a real separable Gaussian (`sigma`, optional `radius`); fluent `GaussianBlur(float)` is **sigma** (ImageSharp-aligned), not a box size. Separable RGBA convolution with radius `⌈3σ⌉` (ImageSharp peer). Prior 3×`BoxBlur` approximation removed; goldens refreshed.
- **BoxBlur:** sliding-window vertical pass (bit-identical).
- **Resize:** nearest-neighbor fast path (integer remap, no weight Precompute).
- **Flip:** correct even-size remaps (`i ↔ n−1−i`); prior center used `n/2` and dropped an edge column/row. Goldens refreshed.
- **Flip:** nearest-neighbor path flips in place (row/column swaps; no full-buffer copy). Vertical flip swaps whole row slices via a scratch buffer (was per-pixel).
- **Resize:** separable two-pass sampling for downscale as well as upscale (Lanczos/Bicubic/etc.); goldens refreshed for shrink paths.

### Fixed
- **PixelArt:** `RotateSprite` sampled from output pixel corners and searched sub-pixel offsets only in the positive direction, so non-cardinal frames drifted up to ~1 px from the pivot (visible jiggle in spin animations). It now maps pixel centers (like `CleanEdgeRotate`) and searches a centered offset range with ties toward zero; `RotateSprite45` golden refreshed and a centroid regression test added.
- **PixelArt docs:** `RotateSprite` / `CleanEdgeRotate` documented positive degrees as counterclockwise; they rotate **clockwise on screen**, same as Processing `Rotate` (behavior unchanged; test pins direction).
- **Sixel:** `SixelGraphics` cleared its pooled band buffer only after a color was used, so a reused `ArrayPool` buffer could leak stale bits into the first band and emit invalid (non-sixel) characters.

## [1.0.0] — Planned

Stability promise only (not a feature dump). Ships after the **0.8.x** break batch + short **0.9.0** RC/dogfood. See [packages](https://chromafx.net/guide/packages.html) SemVer-after-1.0. Tagging / NuGet publish waits for an explicit ask.

## [0.9.0] — Planned

API frozen RC (bugfix only), or `1.0.0-rc`. Tag once 0.8.x dogfood (Lab + samples) stops producing API changes.

## [0.8.0] — 2026-12-06

Final break batch toward **1.0** (API candidate). Includes Retro `Scanlines` / `Crt` (landed on master after 0.7.1). See [migration](https://chromafx.net/guide/migration.html).

### Added
- **Retro:** `Scanlines` and stylized `Crt` filters + fluent helpers (Lab catalog / site filters guide).
- **PixelArt fluent:** `RotateSprite` / `CleanEdge` / `CleanEdgeRotate` overloads match useful ctor params (`emptyColor`, `lineWidth`, `similarThreshold`, `highestColor`).

### Changed
- **PixelArt filters** are `sealed` (parity with Retro).
- **Stability posture:** opaque `Image.Metadata`, Terminal/HtmlArt in Processing, public filter `*Base` classes, and Processing `Numerics` are no longer marked provisional — they ship into the 1.0 surface as-is (typed EXIF and a Terminal package split stay post-1.0).
- **Docs:** Retro palette dither uses Core `OrderedDitherMethod`; Processing adaptive `Quantize` uses `DitherMethod` (includes Floyd–Steinberg) — intentional split, not merged.
- **Native:** document RID matrix (linux-x64/arm64, osx-arm64, win-x64/arm64; no osx-x64); native ABI tracks the package version.

### Removed
- **Breaking:** `IImageProcessingContext.Greyscale()` extension alias — use `Grayscale()`.
- **Breaking:** public `PixelArt2xHelpers` / `PixelArt2xAlgorithm` — **internal** (use `Scale2x` / `Scale4x` / `Scale8x` / `Eagle` / … filters or fluent helpers).
- **Breaking:** `NativeFormats.JpegXl` → `NativeFormats.Jxl` (wire id remains `jxl`).

## [0.7.1] — 2026-12-04

Soft-freeze follow-up, DecodeLimits hardening (including native ambient caps), bit-identical perf, streaming path Save, and `BlockArtOptions`. See [migration](https://chromafx.net/guide/migration.html).

### Added
- **Fluent helpers:** `BlackWhite`, `RedChannel` / `GreenChannel` / `BlueChannel`, `ColorMatrix(Matrix5x5)`, `Replace`, `Grayscale601`, `Threshold(color1, color2, threshold)`.
- **`Image.SetMetadata` / `ClearMetadata`** — `Image.Metadata` is get-only (never null); assign via these helpers.
- **`BlockArtOptions`** — shared `UseHalfBlocks` / `BackgroundColor` base for `AnsiArtOptions` and `HtmlArtOptions`.
- Smoke benches: Solarize, Unsharp, SnnBlur, NormalMap, Glow, Flip (NearestNeighbor).

### Changed
- **Security:** WebP RIFF EXIF/XMP and Native AVIF/JXL metadata copies honor `DecodeLimits.MaxChunkBytes`; `ExifOrientation` JPEG APP1 / PNG chunk caps use ambient `MaxChunkBytes` (not hardcoded). Neighborhood filter radii capped at 256 (`Median` / `SnnBlur` / `Kuwahara` / `OilPaint`). Expanded `HostileDecodeTests` (MaxWidth/Height, animation MaxFrames, BMP `height == int.MinValue`, truncated TGA, JPEG `MaxJpegScans` / oversubscribed DHT / oversized APP1 under tight `MaxChunkBytes`, TIFF strip/tile count cap, ICO DIB dimensions, Native WebP under `DecodeLimits.Push`, GIF sub-block over-cap). Native WebP/AVIF/JXL decode·encode entrypoints take ambient `MaxPixels` / `MaxTotalPixels` / `MaxFrames` (no longer fixed SafeDefault-only C hardcaps; rebuild native binaries with the package). JPEG XL refuses BASIC_INFO→decode size mismatch (AVIF parity) in C and managed wrappers. GIF extension/`SkipSubBlocks` and NETSCAPE app-extension reads cap at 65 536 sub-blocks.
- **`Rectangle.Clamp`** returns a new value (no mutate-and-return-this).
- **`ImageMetadata.Exif`** clones on get and set (opaque bag contract unchanged).
- **Path `Save`/`SaveAsync`:** encode directly into a temp `FileStream`, then atomic `File.Move` (no full encoded payload in a `MemoryStream`); shared `EncodeToFileAtomically` helper.
- **Perf (bit-identical):** NormalMap one clone; Unsharp/SnnBlur pooled snapshots; Glow/Vignette row hoist; Flip NearestNeighbor row remap; JPEG DQT span write; GIF octree / PNG IDAT / Native read uninitialized or pooled buffers; PixelArt upscalers + rotation pool via `FilterBufferPool`; FractalNoise luma buffer (no full Perlin `Image`); Sixel sample/encode scratch pooled.
- **Native build:** seed `libavif/ext/aom` from `storage.googleapis.com/aom-releases` so CI does not FetchContent flaky `aomedia.googlesource.com` archives.

### Removed
- **Breaking:** `Processing.Numerics.Rectangle.Top` / `Bottom` → `MaxY` / `MinY` (same Vector4 layout; y-down).
- **Breaking:** `Processing.Numerics.Distance` is **internal**.
- **Breaking:** `Image.Metadata` setter removed — use `SetMetadata` / `ClearMetadata`.
- **Breaking:** `AnsiArtOptions` / `HtmlArtOptions` now derive from `BlockArtOptions` (not directly from `TerminalArtOptions`); `UseHalfBlocks` / `BackgroundColor` live on the base.

## [0.7.0] — 2026-12-02

Soft-freeze reshape plus DecodeLimits, still metadata, Terminal Sixel, and related security/perf work since 0.6.7. See [migration](https://chromafx.net/guide/migration.html).

### Added
- **Path `Save`/`SaveAsync` with `ImageFormatKey`** — encode by registry key then write atomically (extension optional for codec selection), matching stream overloads.
- **`DecodeLimits`** — process-wide `Default` / `SafeDefault` (32M pixels, 256 MiB input, 16 MiB chunks, 10k frames) plus `Push` / per-call `Image.Load`/`Animation.Load` overloads; managed codecs and Native wrappers honor the ambient limits.
- **`ChromaFx.Processing.Terminal` Sixel** — `SixelGraphics.FromImage` / `AppendFromImage` (octree palette, DCS); `TerminalImageProtocol.Sixel` and `SupportsSixel` in capability detection (Kitty → iTerm2 → Sixel → ANSI → ASCII).
- **`TerminalCellMetrics`** — probes cell pixel size (`CSI 16 t`, fallback `CSI 14 t`+`18 t`) so default ASCII/ANSI `CharacterAspect` matches the live terminal (falls back to 2). Auto ASCII also applies `AsciiGlyphAspectBias` (1.05) so ramp glyphs match half-block proportions.
- **Still `Image.Metadata` EXIF·XMP** — TIFF (bag + tag 700), WebP (RIFF `EXIF`/`XMP `), AVIF (libavif), JPEG XL (`Exif`/`xml ` boxes); orientation forced to **1** on write (same model as JPEG/PNG). Native animations stay pixels-only.

### Changed
- **Security:** Managed codecs and Native probes/encodes honor `DecodeLimits` (pixels, input bytes, animation frames, JPEG scans/blocks); seekable `Image`/`Animation` decode rejects oversized streams before format probe; GIF no longer hangs on truncated streams; PNG IDAT concat is linear with capped chunks and IEND termination, rejects IDAT too small for the declared size before canvas allocate, caps total/IDAT chunk counts, and seeks remaining length before chunk allocate; JPEG requires DHT/DQT before SOS, rejects oversubscribed Huffman tables, skips oversized APP1; GIF/JPEG encode reject dims &gt; 65535; BMP rejects `height == int.MinValue`, seeks remaining length before pixel allocate, and bounds header gap skips; TGA rejects truncated payloads before renting the pixel buffer; TIFF caps strip/tile table size; metadata walks honor `MaxChunkBytes`; AVIF still decode refuses Parse/NextImage size mismatch; `ByteSimd` Pack/Unpack guard lengths; `PixelBuffer`/`Resize`/pixel-art upscalers use checked sizes; `BoxBlur` caps kernel size and lazy-builds `Matrix`; path `Save`/`SaveAsync` encode then replace atomically; `ImageFormats.Register` ensures built-ins first; unseekable input uses `ArrayBufferWriter`. **ChromaLab:** layer add/duplicate enforce `MaxTotalLayerPixels` (128 M); filter apply/preview pre-checks growth (scale/hq/resize) against interactive limits.
- **Perf:** BMP decodes straight into `Image`; `Image.Load` on GIF stops after frame 0 and drops LZW index buffers after RGBA composite; Native decode prefers zero-copy `MemoryStream` buffers; unseekable buffer + `ReadAll` share one publicly-visible array; WebP still decode uses `WebPDecodeRGBAInto`; TIFF encode row-copies via `MemoryMarshal`, LZW bit accumulator, 8-bit RGB(A) blit, and Deflate strip without `ToArray`; PNG metadata walk seeks past IDAT and duplicate EXIF/XMP; path `Save` writes temp from buffer span; `Blend` applies Normal opacity in-loop (no overlay clone), parallelizes rows, adds `SharingOverlay`; `FloodFill` uses a bitset + packed queue; JPEG segment dispatch table is static; progressive JPEG keeps coefficients in one int slab per component; Retro snapshot filters use pooled `PixelSnapshot` instead of `Image.Clone`; Lightning/Fire rent float scratch; `Unsharp` uses one blur temp; `Resize.CreateFrom` avoids full-res clone for thumbnails; `ImageSimilarity.Ssim` sliding window sums + vector RGB accumulate; `Solarize` integer distance-squared / XOR invert (bit-identical). **ChromaLab:** undo/redo ~1 GiB byte budget; layer-move clones on commit; mutate/macro/paint/move/rebuild reuse `CompositeInto` when size matches; paint/move preview ~60 Hz with single-layer dirty-row updates; filter preview reuses a composite scratch; layer-panel thumbnails cache hits.
- **Drawing:** fills (`Rectangle` / `Polygon` / `FloodFill`) honor `Color` alpha via compositing; thick strokes use a soft circular brush; ellipse fill/outline edges are anti-aliased. Stroke width 1 stays Xiaolin Wu.
- **API soft-freeze:** Animation delays are explicitly GIF centiseconds (`DelayCsToTimeSpan` / `TimeSpanToDelayCs` helpers); `DecodeLimits.Ensure*` are codec/host enforcement hooks (now internal). Path `Save`/`SaveAsync` accept `ImageFormatKey` (same as stream).

### Removed
- **Breaking:** `Scale2xHelpers` — use `PixelArt2xHelpers.ApplyPasses(image, PixelArt2xAlgorithm.Scale2x, passCount)` (Scale4x/Scale8x unchanged).
- **Breaking (API soft-freeze):** `Animation.Delay` / `FrameDelays` / `GetFrameDelay(int)`→`short` / `SetFrameDelay(int, short)` / `SetAllFrameDelays` — use `DelayCs` / `FrameDelaysCs` / `GetFrameDelayCs` / `SetFrameDelayCs` / `SetAllFrameDelaysCs` (GIF centiseconds). `GetFrameDelay`/`SetFrameDelay` now take/return `TimeSpan`. Affine resampling filter `Scale` → `AffineScale` (prefer fluent `Resize`). `IImageProcessingContext.Greyscale` → `Grayscale` (`Greyscale()` remains an extension alias). `DecodeLimits.Ensure*` and `Processing.Numerics.Random` are **internal** (codec/host friends: IO, Native, Lab). Built-in `FormatBase` / `*Format` types, resampling kernel types (`IResamplingFilter`, `*Filter` kernels, `ResamplingKernels`, `Weights`), and `OctreeNode` are **internal** — use `ImageFormats` + typed encoders and `ResamplingFilter` enum on `Resize`/`AffineScale`.
- **Breaking (API reshape):** `Color` channels `Red`/`Green`/`Blue`/`Alpha` → `R`/`G`/`B`/`A`; `IntData` → `Packed`; named `RedColor`/`GreenColor`/`BlueColor` → `Red`/`Green`/`Blue`; `Grey*` → `Gray*`; named colors are `static readonly`; mutating instance ops removed (use operators); drop `implicit Color(string)` / `implicit byte[]`. `Image.Buffer` / public `PixelBuffer` removed — use `GetRowSpan`/`PixelSpan`/`Fill`; `ReCreate` internal. `Octree` / `OrderedDither` / `Palette` / `FloatExtensions` / `ByteExtensions` internal (`OrderedDitherMethod` stays public). `Greyscale709`/`601` → `Grayscale709`/`601`; `Pixellate` → `Pixelate`; `Matrix5X5` → `Matrix5x5`; `ResizeOptions` → `ResizeAnchor`; drawing `Rectangle` → `DrawRectangle`; `TerminalCellMetrics` parse/test hooks internal.

## [0.6.7]

### Added
- **`ChromaFx.Native` animated decode and encode** for WebP, AVIF, and JPEG XL (`Animation.Load` / `Save`, typed `IAnimationEncoder`). `Image.Load` returns frame 0. WebP is `libchromawebp` (demux + mux).

## [0.6.6]

### Added
- **`ChromaFx.Retro` `Fire`**: optional `imageInfluence` (0–1) luma-seeds bottom sparks and gates upward heat so flames follow the photo; default `0` keeps classic RNG-only fire.

## [0.6.5]

ImageSimilarity / ColorDifference / Image.Metadata, Curves / Perspective, filter renames, JPEG/PNG/GIF/BMP encode–decode perf.

### Added
- **`ImageSimilarity`** (Core): `Mse` / `Rmse` / `Mae` / `Psnr` / `Ssim` / `CountDifferingPixels` / `CreateDiffImage` — RGB metrics on same-size images (alpha ignored); not an `IFilter`.
- **`ColorDifference`** (Core): CIE76 ΔE — `Cie76(Color|CieLab)` and `MeanCie76(Image, Image)`.
- **`Image.Metadata`** (Core): optional EXIF (TIFF IFD bytes) + XMP; JPEG/PNG decode captures and encode writes back (orientation tag forced to 1).
- **`Curves`** — master RGB tone curve (piecewise-linear). Fluent: `Curves(black?, mid?, white?)` or `Curves(points)`.
- **`Perspective`** — trapezoid warp (horizontal/vertical inset). Fluent: `Perspective(horizontal?, vertical?)`.

### Changed
- **Breaking**: Filter renames — `Constrict` → `Erode`, `Sepiatone` → `Sepia`, `XOr` → `Xor`, `RedFilter`/`GreenFilter`/`BlueFilter` → `RedChannel`/`GreenChannel`/`BlueChannel`, `PolaroidColorMatrix`/`LomographColorMatrix` → `PolaroidMatrix`/`LomographMatrix`, and public `*BaseClass` bases → `MatrixFilterBase` / `AffineTransformBase` / `ConvolutionBase` / `Convolution2DBase` / `ShapeFilterBase` / `ProcessingPipelineBase`.
- Internal IO cleanup: file names match types (BMP `Rgb*Bit`, `Crc32`, `Idct`/`Fdct`, `Eof`, `LzwEncoder`, histogram/`SnnBlur` filenames); JPEG `YcbcrImg` → `YCbCrImage`; format `IEncoder` → `IFormatEncoder` (public `IImageEncoder` unchanged); `FilterBufferPool` file moved under `Processing/Internal` (namespace unchanged).
- Perf (GIF/BMP encode–decode): GIF frame expand uses a `uint[256]` palette LUT (LZW table pooling was a net loss); BMP RGB24 PackBgr/Encode unpack via `ByteSimd` unaligned helpers (bit-identical).
- Perf (JPEG/PNG encode–decode): integer RGB→YCbCr + buffered emit + FDCT column SIMD on encode (JPEG bytes may change; goldens refreshed); decode keeps AC-zero IDCT rows + column SIMD, fancy upsample SIMD + pooled chroma temps (row-IDCT SIMD / wider Huffman LUT / vector clamp-store were net losses); PNG SIMD filter `Score`, RGB8 pack, in-place scanline filter, pooled `<8bpp` expand.
- Perf: JPEG/PNG EXIF·XMP + orientation in one header walk; `ColorDifference` sRGB→Lab LUT; `ImageSimilarity.Ssim` luma via `ArrayPool`; `Perspective` stack homography + tighter bilinear.
- Perf (SIMD): `ByteSimd.AbsDiff` / opaque-alpha fill (AVX2/SSE2/AdvSimd); `ImageSimilarity` diff/MSE/SSIM luma use hardware paths; color-matrix packing avoids `Vector` indexer; EXIF orientation 2/3/4 use row reverse/copy.

### Removed
- Dead unused PNG `Formats/Png/Format/Filters` types (`IScanFilter` / `FilterBaseClass` / No·Sub·Up·Average·Paeth); live path remains `Data.cs` + `ByteSimd`.

## [0.6.4]

Retro Millennium / classic FX / plasma / fire, FilmGrain, Quantize + drawing/blend extensions, ManagedFormats flatten, multi-size ICO / TIFF Deflate / win-arm64.

### Added
- Samples: `samples/PixelArt` (upscalers → PNG) and `samples/NativeCodecs` (still WebP/AVIF/JXL round-trip; needs `native/build.sh`).
- Drawing: `Polygon` / `Polyline` (optional stroke width; width 1 is AA, wider uses an opaque square brush), `FloodFill` (4-connected exact-color). Fluent: `DrawPolygon`, `DrawPolyline`, `FloodFill`.
- **`FilmGrain`** — soft luminance-biased grain (optional dye chroma + seed). Fluent: `FilmGrain(amount?, size?, colorAmount?, seed?)`.
- **`ChromaFx.Retro`**: optional ordered dither on quantizers via `OrderedDitherMethod` (`None`, `Bayer4x4`, `Bayer8x8`) and `strength`. Default `None` keeps undithered snaps bit-identical. Fluent: `WebSafeQuantize(dither, strength)`, same pattern on `CgaQuantize` / `EgaQuantize` / `VgaQuantize`.
- **`ChromaFx.Retro`**: `BadWebScale` — nearest-neighbor downsample then upsample (optional web-safe on the small image). Fluent: `BadWebScale(factor, webSafe, dither, strength)`.
- **`ChromaFx.Retro`**: `Bevel` — soft lighten/darken edge bevels (raised/pressed, optional expand + strength); `RetroMode` (nearest-neighbor resolution snap, default 320×200). Fluent: `Bevel(...)`, `RetroMode(w, h)`.
- **`ChromaFx.Retro` v2 (Millennium)**: `Halftone`, `ChromaticAberration`, `CcdBloom`, `LensFlare`, `LiquidChrome`, `PlasticWrap`, `JpegBlocks` (NxN crush; not a DCT codec).
- **`ChromaFx.Retro` v2b**: `PageCurl`, `Warp` (`Twirl` / `Pinch` / `Sphere`), `GlassLens`, `Kaleidoscope`, `VortexTile`, `Lightning`, `FractalNoise`.
- **`ChromaFx.Retro` v3**: `Plasma`, `Fire` (demoscene hokey). Fluent helpers for all of the above.
- **Blend modes**: `BlendMode` (`Normal`, `Multiply`, `Screen`, `Overlay`, `SoftLight`) on `Blend`; fluent overload `Blend(overlay, alpha, mode)`.
- **`Levels`** — input/output black–white + midtone gamma (0–1). Fluent: `Levels(...)`.
- **`EdgeDetect`** — greyscale + Laplace preset. Fluent: `EdgeDetect()`.
- **`MorphOpen` / `MorphClose`** — erode↔dilate. Fluent: `MorphOpen(r)`, `MorphClose(r)`.
- **Effects P2b**: `Duotone`, `Colorize`, `MotionBlur`, `ShadowsHighlights`, `OilPaint` (+ fluent helpers).
- **`Quantize`** — octree palette reduction (2–256 colors; shared Core octree with GIF) with `DitherMethod` (`None`, `Bayer4x4`, `Bayer8x8`, `FloydSteinberg`). Alpha preserved. Fluent: `Quantize(maxColors, dither, strength)`.
- **ICO multi-size encode**: `IcoEncoder.Encode(stream, images)` writes 1–256 PNG entries (each ≤256×256). Decode still returns the largest.
- **`TiffEncoder.Compression`**: `TiffCompression.None` (default) or `Deflate`.
- **Native**: `win-arm64` RID in `native/build.sh` and CI (`windows-11-arm`).
- **`ChromaFx.Core.Quantization`**: shared `Octree` / `OrderedDither` / `OrderedDitherMethod` / `Palette.NearestRgb` used by GIF encode, Processing `Quantize`, and Retro.

### Changed
- **Breaking**: `QuantizeDitherMethod` → `DitherMethod`; Retro `RetroDitherMethod` → Core `OrderedDitherMethod`. Bayer strength scales unchanged (Quantize ~±32, Retro ~±127.5 at strength 1).
- **Breaking**: `Quantize` / `DitherMethod` live in `ChromaFx.Processing.Filters` (not `…Filters.Quantize`).
- **Breaking**: Mechanical Processing namespaces flattened — `IFilter` is `ChromaFx.Processing.Filters.IFilter` (was `…Filters.Interfaces`); resampling kernels live in `…Filters.Resampling` (was nested `ResamplingFilters` / `BaseClasses` / `HelperClasses`); `ResamplingFiltersAvailable` → `ResamplingFilter`. Filter **category** namespaces (`Effects`, `Convolution`, …) unchanged. Source folders match those namespaces (no `BaseClasses` / `Enums` / `Interfaces` / `ResamplingFilters` nesting under Processing filters; Core color spaces under `Colors/`; extensions at Core project root).
- **Breaking**: Format id holder renamed `FileFormats` → `ManagedFormats` (parallel to `NativeFormats`; registry remains `ImageFormats`).
- **Breaking**: Core float helpers are `FloatExtensions` in `ChromaFx.Core` (was public class `Extensions` under `…ExtensionMethods`); color-space types are `ChromaFx.Core.Colors` (was `…Colors.ColorSpaces`).
- GIF octree quantizer uses Core `Octree` under `Gif.Quantizers` (dropped nested `…Quantizers.Octree` namespace).
- Typed IO encoders share `EncoderIO` stream→`BinaryWriter` helper (byte-identical encode paths).
- TGA / ICO / TIFF formats call codecs directly (thin internal `Encoder`/`Decoder` wrappers removed). Classic PNG/BMP/GIF/JPEG still use `IEncoder`/`IDecoder`.
- **Breaking**: `FilterList` → `ResamplingKernels.Create(ResamplingFilter)` (fresh kernel instances; no shared mutable dictionary).
- Managed TGA/ICO/TIFF sniff via shared `FormatProbe`; Robidoux/Mitchell share Keys-cubic math; Lanczos3/8 share kernel helper; `Octree.BitsNeeded` shared by Quantize and GIF encode.
- Bit-identical perf: `Octree.TryGetPaletteIndex` (no exception storm on ordered dither), Bayer `BuildBiasTable`, Quantize Floyd error buffers via `FilterBufferPool`, OilPaint histogram `ArrayPool`, MotionBlur precomputed deltas, Affine row hoist.
- **`AdaptiveEqualize`** (default RGB sliding path): integer CDF remap so Mac/Ubuntu goldens match. Custom `IHistogram` / HSV adaptive path unchanged (still float).

### Removed
- Unused Core `StreamExtensions` and `FloatExtensions.ToVector4`.
- GIF `IQuantizer` / `QuantizerBase` (internal `OctreeQuantizer` is sealed and self-contained).
- Retro `RetroOrderedDither` thin wrap (call sites use `OrderedDither` with `RetroBiasScale`).
- Public `FilterList` (use `ResamplingKernels.Create`).
- **`ChromaFx.Native`**: `osx-x64` RID binaries (package ships linux-x64, linux-arm64, osx-arm64, win-x64, win-arm64).

## [0.6.3]

Managed ICO, EXIF orientation, KelvinTint/Tint/WhiteBalance, HtmlArt, Retro quantize, plus filter correctness and perf.

### Added
- **`KelvinTint`** (Helland blackbody illuminant tint; replaces `Temperature`) and **`Tint`** (green↔magenta). Fluent: `KelvinTint(kelvin)`, `Tint(amount)`.
- **`WhiteBalance(kelvin, tint?)`** (inverse Helland correction) and **`AutoWhiteBalance`** (`GrayWorld` / `WhitePatch`). Fluent helpers match.
- Many Processing fluent helpers: `Median`, `Unsharp`, `Posterize`, `Solarize`, `Jitter`, `Glow`, `Vignette`, `Blend`, `AdaptiveThreshold`, `Canny`, `DrawLine`, `Skew`, `Translate`, `ResizeCanvas`, `AdaptiveEqualize`, `Logarithm`, `Alpha`, `Kodachrome`, `Polaroid`, `Lomograph`, `Kuwahara`, `SnnBlur`, …
- **`ChromaFx.Processing.HtmlArt`** — `ToHtmlArt` / `AppendHtmlArt` / `WriteHtmlArt` with `HtmlArtOptions` (fixed-width colored HTML; half-block / full-block sampling shared with terminal ANSI). Split from `Terminal` ASCII/ANSI/Kitty/iTerm2 APIs. Sample renamed `samples/TextArt`.
- Opt-in **`ChromaFx.Retro`** (not in the meta-package): `WebSafeQuantize` (Netscape 6×6×6), `CgaQuantize` (Mode 4 / RGBI / mono palettes), `EgaQuantize` (64-color `00/55/AA/FF` approximation), `VgaQuantize` (6-bit DAC levels). Alpha preserved.
- Managed ICO. Decode uses the largest image in the file (PNG, or uncompressed 1/4/8/24/32-bit BMP plus the AND mask). `IcoEncoder` writes PNG image(s), at most 256×256 each. `ManagedFormats.Ico` is `ico`.

### Removed
- **`Temperature`** — use `KelvinTint` (same Helland math; illuminant tint, not white balance).

### Changed
- JPEG, PNG, TIFF, and WebP decode bake EXIF/TIFF orientation (tag 274, values 1–8) into the pixels. TIFF no longer rejects orientations other than top-left. The saved file does not keep the orientation tag, so a later load does not rotate twice.
- Bit-identical performance pass: AdaptiveThreshold, Kuwahara, Pointillism, Resize, and NonMaximalSuppression reuse `FilterBufferPool`; PNG encode/decode scanlines and TGA decode reuse `ArrayPool<byte>`; PerlinNoise drops a redundant full-image `Color[]`.
- JPEG baseline decode reuses one coefficient block and dequantizes/stores through spans (no per-block allocation); the IDCT indexes coefficients without bounds checks; the entropy bit reader refills up to 64 bits from buffered bytes and stops at markers instead of reading one byte at a time and unreading; the IDCT column pass and YCbCr→RGB conversion use `Vector128` SIMD with the same integer arithmetic (bit-identical output).
- Filters: `Median` and `AdaptiveEqualize` slide per-channel histograms instead of sorting/rebuilding per pixel; `Kuwahara` and `AdaptiveThreshold` use column sums; `Dilate`/`Constrict` are separable; `PerlinNoise`/`Turbulence` generate rows in parallel; TGA encodes whole rows and decodes uncompressed 24/32-bit directly (bit-identical output).

### Fixed
- Terminal/HTML art: half-block auto `CharacterAspect` is `2` (same as ASCII/full-block). The old `1` made images look about half as wide as they should on typical monospace cells.
- PNG: decoding files with `iTXt` / `tEXt` chunks no longer throws `NullReferenceException` (`Properties` list was never initialized).
- JPEG: progressive files with restart intervals decode (non-interleaved scans counted restart intervals per interleaved MCU instead of per block and failed with `MissingFf00`).
- Pixellate averages the neighborhood pixels (was always sampling the block origin) and no longer divides by zero or hangs for `PixelSize <= 1`.
- NonMaximalSuppression visits the top-right diagonal during hysteresis (`Right` bound was mistyped as `Left`); strong edges are marked before a serial flood (no parallel races); isolated strong pixels are kept.
- Jitter gathers from a source snapshot (was a parallel in-place scramble with races).
- Dilate, Constrict, and Kuwahara preserve alpha instead of forcing opaque.
- Zero/negative aperture or point size is a no-op for Dilate, Constrict, Kuwahara, SnnBlur, Median, AdaptiveThreshold, AdaptiveEqualize, and Pointillism (avoids divide-by-zero / hangs).
- Pointillism empty sample windows no longer divide by zero.
- Resize and affine transforms index precomputed filter weights from `Weights.Left` (clipped windows no longer misalign coefficients).
- Kuwahara uses classic overlapping `(radius+1)²` quadrants (center in all four) and picks by luminance variance instead of channel range.
- `NearestNeighborFilter.GetValue(0)` is `1` (was `|value|`, so the center weight was always zero).
- Affine transforms fill unmapped samples with transparent black `(0,0,0,0)` instead of opaque black.
- Drawing `Plot` alpha-composites onto the destination (Xiaolin Wu coverage no longer overwrites).
- BoxBlur vertical pass keeps alpha, matching the horizontal pass.
- BMP: palette images (1/4/8-bit, RLE8) are opaque (the palette's reserved byte was read as alpha); 1-bit decode uses the palette and the correct 4-byte row stride (rows were truncated); 4-bit keeps the last column on odd widths; 32-bit BI_RGB reads BGRX and BITFIELDS honours the masks; 16-bit BI_RGB defaults to 5-5-5; RLE8 handles end-of-line, delta and absolute runs, and RLE4 is supported; top-down (negative height) files decode upright; BITFIELDS masks after a 40-byte header and gaps before the pixel data are skipped.
- PNG: 1/2/4-bit greyscale scales samples to 0–255 (was 0–1/3/15); 16-bit greyscale and greyscale+alpha read the high byte of each sample.
- JPEG: 4:2:0 and 4:2:2 chroma is upsampled with the standard triangle filter instead of pixel replication, and YCbCr→RGB uses 16-bit fixed point. Small or sharp-edged images no longer show blocky colour (the 9×3 `rgb.jpg` was off by up to 94 levels; decoded pixels are now within 3 levels of libjpeg).
- TIFF: LZW switches code width one code early, as the TIFF spec requires ("early change"); LZW files from libtiff/Pillow no longer fail as corrupt.

## [0.6.2]

Managed TGA and TIFF, plus still WebP, AVIF, and JPEG XL in `ChromaFx.Native`. The meta-package stays free of native binaries.

### Added
- `ChromaFx.Native` still-image WebP and AVIF decode/encode (bundled `libwebp` 1.6.0 and `libavif` 1.3.0 with dav1d + libaom). `WebPEncoder` / `AvifEncoder` take `Quality` and `Lossless`. Animated WebP/AVIF are rejected. The meta-package stays free of native binaries.
- Managed TGA (types 1/2/3/9/10/11, including RLE) and baseline TIFF (first IFD, strips or tiles, uncompressed / PackBits / LZW / Deflate, 1/4/8-bit bilevel, greyscale, palette, or RGB, optional alpha). Encoders write uncompressed 32-bit TGA and uncompressed 8-bit RGBA TIFF.
- `ChromaFx.Native` still JPEG XL via bundled `libjxl` 0.12.0. `JxlEncoder` takes `Quality` (lossy distance `(100 - quality) / 10`; quality 100 is lossless) and `Lossless`. Animated JPEG XL is rejected.

### Changed
- `ManagedFormats` is no longer an enum. It holds `ImageFormatKey` values for the managed codecs (`bmp`, `png`, `jpeg`, `gif`, `tga`, `tiff`). `Save`, `ToByteArray`, and `ToBase64String` take that key and use the last registered format's `CreateEncoder`.
- WebP, AVIF, and JPEG XL ids live on `NativeFormats` in `ChromaFx.Native` (`webp`, `avif`, `jxl`). A key nothing has registered throws `UnknownImageFormatException`.

## [0.6.1]

Bit-identical performance pass plus opt-in `ChromaFx.Native` stubs. Public API is additive only (`IHistogram.Load(ReadOnlySpan<Color>)`, `Distance.EuclideanSquared`); filter/codec internals cut allocations without changing goldens.

### Added
- `ChromaFx.Native` opt-in stub package — registers WebP/AVIF format probes and typed encoders; Decode/Encode throw until native codecs ship (not in the meta-package).
- `IHistogram.Load(ReadOnlySpan<Color>)` for zero-copy histogram loads.
- `Distance.EuclideanSquared` for compare-without-sqrt paths.
- Benchmarks: Gamma, Posterize, Blend, Median, Equalize, AdaptiveEqualize, GIF decode; AdaptiveThreshold / Crop / BMP RGB24 setup moved out of timed path; BMP RGB24 encode bench.

### Changed
- `ImageFormats.CreateEncoder` / `CreateAnimationEncoder` resolve registered plugins for `ManagedFormats.WebP` / `Avif` (last registration wins).
- `PixelSimd.ApplyRgbLut` uses a packed `uint` unrolled path (Gamma / Posterize); `ApplyChannelLuts` for per-channel tables.
- AdaptiveThreshold, AdaptiveEqualize, Kuwahara, Blend, Median, Dilate, Constrict, SNNBlur, SinWave, and Turbulence cut snapshot / per-row heap allocations.
- Crop / ResizeCanvas use row `CopyTo` instead of per-pixel dest arrays.
- Equalize, StretchContrast, and Logarithm apply via channel LUTs; `RgbHistogram.LoadImage` is row-major.
- BMP RGB24/32 decode/encode packed shuffles; BMP encode skips intermediate RGBA buffer; `Image(byte[])` fills by row `CopyTo`.
- JPEG YCbCr→RGB and greyscale convert write directly into `GetRowSpan` (IDCT unchanged).
- PNG decode writes scanlines into `GetRowSpan` (no intermediate full-image `Color[]`); 8-bit RGB packs with an unrolled path.
- GIF LZW reuses a 256-byte block buffer; drops a dead RestoreToPrevious `lastFrame` copy; frame palette expands via packed `uint` writes; octree quantize hoists row spans.

### Fixed
- `Color(byte, byte, byte, byte)` no longer allocates a temporary array on every construction.

## [0.6.0]

First tag-only NuGet release. Packages are published from `v*.*.*` tags only (no continuous publish on every `master` commit). The `0.5.0-beta.{CI run}` line ends here; 0.x has no `-beta` suffix (SemVer 0.x already signals pre-1.0).

### Added
- `Scale3x` (EPX) — triples width/height; fluent `Scale3x()`.
- `Hq2x` / `Hq3x` / `Hq4x` — Maxim Stepin HQX family (may blend); fluent helpers (adapted from FFmpeg ISC `vf_hqx`).
- `CleanEdge` — torcado cleanEdge upscaler (MIT); fluent `CleanEdge(scale)`.
- `CleanEdgeRotate` — cleanEdge sample-through rotation (1× AABB; cardinal exact); fluent `CleanEdgeRotate(degrees)`.
- `PixelArt2xHelpers` applies any 2× scaler for N passes (Scale4x / Scale8x and tests).

### Changed
- `RotateSprite` follows Xenowhirl RotSprite: similarity Scale2x → 8×, center-pivot NN rotate+⅛ with offset search, detail restore; output sized to rotated AABB (cardinal 90/180/270 exact remap).
- PixelArt hot paths: `CleanEdge` uses a tight source buffer, quadrant neighborhood reuse, and `Parallel.For`; HQX uses interior 3×3 sampling plus reused YUV for pattern/`Diff`.
- CI packs and publishes NuGet only on version tags.

### Fixed
- SaI-family blends (`Scale2xSaI`, `Super2xSaI`, `SuperEagle`) no longer produce semi-transparent edges (avoided `Color.Average` clamp-on-add).
- `RotateSprite` default empty fill is opaque black instead of transparent, so uncovered areas do not show as white wedges.

## [0.5.0-beta]

NuGet versions are `0.5.0-beta.{CI run}` from the packaging commit onward.

### Added
- `Image` / `Animation` load from `ReadOnlyMemory<byte>`, `byte[]`, and `ReadOnlySpan<byte>` (zero-copy when array-backed; span uses one pooled copy).
- `LoadAsync` / `SaveAsync` (async I/O around sync codecs) for images and animations.
- Terminal rendering under `ChromaFx.Processing.Terminal` (ASCII/ANSI, Kitty, iTerm2).
- Sync `Load(Stream)` buffers non-seekable streams.
- Opt-in **`ChromaFx.PixelArt`** (not in the meta-package): Scale2x / Scale4x / Scale8x, Eagle / SuperEagle, Scale2xSaI / Super2xSaI, and `RotateSprite`.

### Fixed
- GIF NETSCAPE 2.0 loop block write/parse and `Animation.RepeatCount` round-trip.
- Path `Save` resolves format before creating/truncating the output file.
- Empty `Animation` still-image fallback throws instead of indexing frame 0.
- BMP 24-bit encode wrote `biSizeImage` / file size as `PixelCount * 4` (RGBA) instead of padded BGR row bytes (`EndOfStreamException` on round-trip).
- BMP golden compares ignore `bfSize` / `biSizeImage` after the size-field fix.

### Changed
- Package line unified to **0.5.0-beta.\*** (was mixed 0.4.0-beta / 1.0.0-beta props).
- CI sets package version on **build** so assembly and nupkg versions match.
- Apache-2.0 license expression on all NuGet packages; SourceLink + `snupkg` symbols.

## [0.4.0-beta] — prior nuget.org line

Earlier prereleases on nuget.org used the `0.4.0-beta.{build}` scheme. See GitHub commits for detail.
