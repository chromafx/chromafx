# Agent guide — ChromaFx

Pure C# image processing library (PNG, JPEG, GIF, BMP, TGA, TIFF, ICO). Targets **net10.0**.

## Layout

| Path | Role |
|------|------|
| `src/ChromaFx.Core` | Image (+ `Metadata`), Color (`R`/`G`/`B`/`A`/`Packed`), Animation, `DecodeLimits`, `ImageSimilarity`, `ColorDifference` (CIE76), exceptions; color spaces in `ChromaFx.Core.Colors`; shared `Quantization/` (`OrderedDitherMethod` public; `Octree` / `OrderedDither` / `Palette` internal) |
| `src/ChromaFx.IO` | Formats, encoders, Load/Save (honor ambient/`DecodeLimits`); `ImageMetadataIO` (JPEG/PNG/TIFF + Native still WebP/AVIF/JXL); `ManagedFormats` ids + `ImageFormats` registry (GIF encode uses Core octree) |
| `src/ChromaFx.Processing` | Filters, Mutate/Clone, numerics; `IFilter` / `Quantize` / `DitherMethod` in `ChromaFx.Processing.Filters`; resampling via public `ResamplingFilter` enum in `…Filters.Resampling` (kernel types internal) |
| `src/ChromaFx.PixelArt` | Opt-in Scale2x / Scale3x / Hq2x–4x / CleanEdge / Eagle / SaI and RotateSprite / CleanEdgeRotate (not in meta-package) |
| `src/ChromaFx.Retro` | Opt-in retro palettes + Bayer, UI/mode helpers, Millennium + classic FX + plasma/fire / Scanlines / Crt (not in meta-package) |
| `src/ChromaFx.TextArt` | Opt-in terminal/HTML text art: ASCII/ANSI, Sixel/Kitty/iTerm2 inline images, capability detection (`ChromaFx.TextArt.Terminal` / `.Html`; not in meta-package) |
| `src/ChromaFx.Native` | Opt-in WebP/AVIF/JPEG XL still + animated (not in meta-package; `native/build.sh`) |
| `src/ChromaFx` | Meta-package only (refs + `buildTransitive` usings) |
| `tests/ChromaFx.Tests` | Unit + golden-file regression |
| `tests/ChromaFx.Benchmarks` | BenchmarkDotNet smoke suite |
| `tests/ChromaFx.Benchmarks.Compare` | Opt-in peer benches vs ImageSharp (not in CI) |
| `samples/TextArt` | ASCII / ANSI / HTML / Kitty / iTerm2 / Sixel smoke |
| `samples/PixelArt` | PixelArt upscalers → PNG out |
| `samples/RetroPipeline` | Photo → fit 320×240 → EGA Adaptive16 → Hq2x (bundled CC0 portrait) |
| `samples/SpriteAnimator` | RotateSprite / CleanEdgeRotate / Rotate spin → GIF + sprite sheet + animated WebP (Native) |
| `samples/NativeCodecs` | Native WebP/AVIF/JXL still + animated round-trip (needs `native/build.sh`) |
| `samples/BatchThumbnailer` | Parallel decode/resize/encode thumbnails (`DecodeLimits`, orientation, metadata) |
| `samples/VisualDiff` | `ImageSimilarity` / `ColorDifference` stats + amplified diff heatmap (CI gate) |
| `samples/AnalogFinish` | Spotlight / masks / dust / paper / toner + seven-segment date stamp → four PNG finishes |
| `samples/FormatInspector` | Format sniff, EXIF/XMP/ICC report, round-trip through every registered codec (`--json`) |

This repository is the library only. Sibling folders in the local workspace (`chromafx-site`, `chromalab`, `github-org`) are documented in the workspace root `AGENTS.md`.

Shared TFMs/version: `Directory.Build.props` (`GeneratePackageOnBuild` is off — use `dotnet pack` when needed). SDK pin: `global.json`. After a `vX.Y.Z` tag ships, bump locals in the same file to `(X.Y.Z+1)-local` and the non-tag CI line in `.github/workflows/dotnet.yml` to `(X.Y.Z+1)-ci.$GITHUB_RUN_NUMBER`. Leave `PackageReleaseNotes` describing the last shipped tag until the next release.

## Commands

```bash
dotnet build -c Release
dotnet test -c Release --verbosity minimal

# NativeCodecTests fail unless native/build.sh has been run; skip them when not touching ChromaFx.Native
dotnet test -c Release --verbosity minimal --filter-not-class ChromaFx.Tests.NativeCodecTests

# Filter one golden test (Microsoft Testing Platform / xunit.v3)
dotnet test -c Release --filter-class ResamplingFilters

# Benchmarks (BenchmarkDotNet; cross-platform. System.Drawing baselines are Windows-only.)
# See tests/ChromaFx.Benchmarks/README.md — categories: Filters, Codecs, Similarity, Baselines, Retro, PixelArt
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --list flat
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter '*'
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter *Filters*

# Peer compare vs ImageSharp (opt-in; see tests/ChromaFx.Benchmarks.Compare/README.md)
dotnet run -c Release --project tests/ChromaFx.Benchmarks.Compare -- --list flat
dotnet run -c Release --project tests/ChromaFx.Benchmarks.Compare -- --filter '*Compare*'
```

Tests use **Microsoft Testing Platform** (`global.json` `test.runner` + xunit.v3). `Directory.Build.props` sets `<RollForward>Major</RollForward>` so local hosts with only a newer runtime (e.g. .NET 11) can still run `net10.0` apps; CI (`.github/workflows/dotnet.yml`) pins Ubuntu + .NET 10 SDK for the real TFM. Native codecs are cached by a hash of `native/`; CI compiles them on a cache miss, a version tag, or a manual run, and other runs restore those binaries. A manual run on `master` or `legacy` replaces that cache. Benchmarks are **not** in CI.

## Conventions agents must follow

1. **Minimal diffs** — match existing style; no drive-by refactors.
2. **Commit only when asked** — logical groups; never push unless asked.
3. **Do not commit** `tests/**/TestOutput/`, `BenchmarkDotNet.Artifacts/`.
4. **Streams** — prefer `ReadExactly` over `Stream.Read` for fixed-size reads (CA2022 on net10). Partial reads in loops are OK when intentional.
5. **Pixels** — prefer `image.GetRowSpan(y)[x]` for filter/IO pixel access. Do not treat `PixelSpan` as tightly packed (`Stride` may exceed `Width`). Tight `Color[]` temps sized to `PixelCount` still use `y * Width + x`. For encoders, copy logical rows (`CopyRgbaBytesTo` / `MemoryMarshal.AsBytes(GetRowSpan(y))`), not full `AsBytes()` storage. Public fill is `image.Fill(color)` (`PixelBuffer` / `ReCreate` are internal).
6. **Filter goldens** — serial via `[Collection("FilterCollection")]`. Compare BMP bytes; Rotate/Skew/Warp/LiquidChrome/VortexTile allow up to 500 differing pixels (`TestBaseClass`) for Mac↔Linux libm drift.
7. **Regenerate goldens carefully** — copy failing output from `TestOutput/` into `ExpectedResults/` only after confirming the code change is correct. CI runs on **Ubuntu**; resampling/affine FP can still differ across OS/CPU. Default `AdaptiveEqualize` uses integer CDF (cross-platform). Do **not** refresh goldens for bit-identical refactors — leave the Ubuntu-proven BMPs. Prefer regenerating intentional visual changes on Linux, or fix from CI `TestOutput` artifacts rather than trusting a macOS-only refresh for floaty filters.
8. **Quantization / dither** — Core owns the shared octree and Bayer tables. Processing `Quantize` ordered dither uses `OrderedDither.QuantizeBiasScale` (~±32 at strength 1); Retro uses `OrderedDither.RetroBiasScale` with rounding (~±127.5). Do not unify those scales without intentional golden regen. Keep layering: IO and Processing both depend only on Core (no IO↔Processing).
9. **PNG roundtrips** — compare decoded pixels (`CheckDecodedPngCorrect`), not encoded bytes. Prefer the same for JPEG/GIF if changing those tests.
10. **Seeded filters** — every filter using randomness must accept `int? seed = null` and produce deterministic output across runs and threads when `seed` is provided.
11. **Copyright headers (Apache 2.0)** —
   - **JaCraig / Structure.Sketching originals** (including files that lacked a notice): keep `Copyright 2017–2020 JaCraig` and use `Modifications Copyright 2023–2026 Ho Tzin Mein`. Never strip JaCraig.
   - **New files** authored for ChromaFx: `Copyright YYYY Ho Tzin Mein` only (use a year range if the file spans years).
   - Keep the full Apache license block; do not rewrite years on untouched files.

## Where to look

- Path-scoped agent rules (local only, gitignored): `.cursor/rules/` (also `.devin/rules/`)
- Filter harness: `tests/ChromaFx.Tests/BaseClasses/FilterTestBaseClass.cs`
- Golden compare / tolerance: `tests/ChromaFx.Tests/BaseClasses/TestBaseClass.cs`
- Parallelism: `tests/ChromaFx.Tests/BaseClasses/FilterCollection.cs`
