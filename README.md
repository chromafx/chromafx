![ChromaFx — .NET image processing library](assets/banner.png)

[![Build Status](https://github.com/chromafx/chromafx/actions/workflows/dotnet.yml/badge.svg)](https://github.com/chromafx/chromafx/actions) 
[![NuGet](https://img.shields.io/nuget/v/ChromaFx.svg)](https://www.nuget.org/packages/ChromaFx/) 
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](LICENSE)

Modern .NET image processing library.

A lean, managed alternative for .NET apps that need image processing without native codec DLLs.

**Key points:**
- Pure managed C# on .NET 10 — no third-party NuGet dependencies, no native codec binaries to deploy (BMP, PNG, JPEG, GIF, TGA, TIFF, ICO)
- Uses `Span<T>`, `ArrayPool`, and SIMD on key paths
- Explicit `Mutate` / `Clone` processing API with a pipeline-friendly fluent context
- Typed encoders (`JpegEncoder`, `PngEncoder`, …) and a public `ImageFormats` registry for extensions
- `Load` / `LoadAsync` from path, stream, `byte[]`, memory, or span; matching `Save` / `SaveAsync`
- `DecodeLimits` for untrusted input (default 32M pixels / 128M anim total / 256 MiB) — tighten per call or via `DecodeLimits.Default`
- Terminal rendering (`ChromaFx.Processing.Terminal`) — ASCII/ANSI art plus Kitty, iTerm2, and Sixel inline images; HTML art in `ChromaFx.Processing.HtmlArt`
- Adaptive `Quantize` in Processing (`DitherMethod`, shared Core octree with GIF encode)
- Opt-in packs: [`PixelArt`](https://www.nuget.org/packages/ChromaFx.PixelArt/), [`Retro`](https://www.nuget.org/packages/ChromaFx.Retro/), [`Native`](https://www.nuget.org/packages/ChromaFx.Native/) (WebP / AVIF / JPEG XL) — see Packages below

## Performance & Architecture

Fully managed on .NET 10 — no native codec binaries for Docker/Lambda multi-arch. Native code can still edge out pure managed pixel loops; ChromaFx prioritizes deployability and allocation-conscious processing for typical decode → filter → encode pipelines. Measure with `tests/ChromaFx.Benchmarks` for your scenario.

## Packages

| Package                | Description                                                                 | NuGet Link                                               |
|------------------------|-----------------------------------------------------------------------------|----------------------------------------------------------|
| `ChromaFx`             | Meta-package for .NET 10 (`Core` + `IO` + `Processing`).                    | [ChromaFx](https://www.nuget.org/packages/ChromaFx/) |
| `ChromaFx.Core`        | Core types (`ImageSimilarity`, `ColorDifference`, `Image.Metadata`).       | [ChromaFx.Core](https://www.nuget.org/packages/ChromaFx.Core/) |
| `ChromaFx.IO`          | Image file IO; JPEG/PNG/TIFF EXIF·XMP preserve (Native still bags with WebP/AVIF/JXL). | [ChromaFx.IO](https://www.nuget.org/packages/ChromaFx.IO/) |
| `ChromaFx.Processing`  | Filters and effects (`Curves`, `Perspective`).                             | [ChromaFx.Processing](https://www.nuget.org/packages/ChromaFx.Processing/) |
| `ChromaFx.PixelArt`    | Opt-in pixel-art upscaling (Scale2x / Scale3x, Hq2x–4x, CleanEdge, Eagle, SaI) and `RotateSprite` / `CleanEdgeRotate`. Not in the meta-package. | [ChromaFx.PixelArt](https://www.nuget.org/packages/ChromaFx.PixelArt/) |
| `ChromaFx.Retro`       | Opt-in retro palettes + Bayer, UI/mode helpers, Millennium / classic FX / plasma / fire. Not in the meta-package. | [ChromaFx.Retro](https://www.nuget.org/packages/ChromaFx.Retro/) |
| `ChromaFx.Native`      | Opt-in WebP, AVIF, and JPEG XL (still + animated). Not in the meta-package. | [ChromaFx.Native](https://www.nuget.org/packages/ChromaFx.Native/) |

- Use `ChromaFx` for new projects targeting .NET 10.
- Use `ChromaFx.Core`, `ChromaFx.IO`, and `ChromaFx.Processing` for modular usage.
- Add `ChromaFx.PixelArt` for Scale2x / Scale3x / Hq2x–4x / CleanEdge / Eagle / SaI or `RotateSprite` / `CleanEdgeRotate`.
- Add `ChromaFx.Retro` for retro palettes, UI/mode helpers, and FX through plasma/fire (see [filters guide](https://chromafx.net/guide/filters.html#retro-package)).
- Add `ChromaFx.Native` for WebP, AVIF, and JPEG XL (still + animated).

## Installation

NuGet gallery is **0.7.1**; master is the **0.8 / 1.0-candidate** break batch (tag-only releases):

```bash
dotnet add package ChromaFx
# optional:
dotnet add package ChromaFx.PixelArt
dotnet add package ChromaFx.Retro
dotnet add package ChromaFx.Native   # WebP / AVIF / JPEG XL
```

## Samples

| Project | What it shows |
|---------|----------------|
| [`samples/TextArt`](samples/TextArt) | ASCII / ANSI / HTML / Kitty / iTerm2 / Sixel |
| [`samples/PixelArt`](samples/PixelArt) | Scale2x / HQX / Eagle / SaI / CleanEdgeRotate → PNGs |
| [`samples/NativeCodecs`](samples/NativeCodecs) | WebP / AVIF / JPEG XL still + animated round-trip (needs `native/build.sh`) |

```bash
dotnet run --project samples/TextArt
dotnet run --project samples/PixelArt
./native/build.sh && dotnet run --project samples/NativeCodecs
```

## Getting Started

```csharp
// With PackageReference to ChromaFx, common namespaces are injected.
var thumb = Image.Load("input.png")
    .Clone(ctx => ctx
        .Resize(200, 200)
        .Rotate(90)
        .Invert());

thumb.Save("output.jpg", new JpegEncoder { Quality = 85 });

Image.Load("input.png")
    .Mutate(ctx => ctx.Resize(800, 600).Brightness(0.1f))
    .Save("output.png");
```

```csharp
var fromBytes = Image.Load(pngBytes);                 // zero-copy when array-backed
var image = await Image.LoadAsync("input.png");       // async read, sync decode
Console.Write(image.ToAsciiArt(new AsciiArtOptions { MaxWidth = 40, Invert = true }));
```

### API notes

- Prefer the `ChromaFx` meta-package (`ChromaFx.Core` + `.IO` + `.Processing`). Add PixelArt / Retro / Native packs separately (see Packages).
- **Decode limits:** untrusted bytes use `DecodeLimits.Default` (32M pixels per frame, 128M total animation pixels, 256 MiB input, 16 MiB chunks, 10k frames). Override per call (`Image.Load(stream, limits)`) or `using (DecodeLimits.Push(limits))`. Hostile decode failures throw `ImageException`.
- `Image.Load` / `Save` / `ImageFormats` live in **IO**; Mutate/Clone in **Processing**.
- Fluent context: core ops on `IImageProcessingContext`, more via extensions (`BoxBlur`, `Saturation`, `Dilate`, …); greyscale op is `Grayscale()`; escape hatch `Apply(IFilter)`.
- Typed encoders: `ChromaFx.IO.Encoders` (`JpegEncoder`, `PngEncoder`, `BmpEncoder`, `GifEncoder` as `IAnimationEncoder`, `TgaEncoder`, `TiffEncoder`, `IcoEncoder`). Native pack: `WebPEncoder` / `AvifEncoder` / `JxlEncoder`.
- JPEG/PNG/TIFF and Native still WebP/AVIF/JPEG XL decode apply EXIF orientation where available and preserve `Image.Metadata` (EXIF·XMP) on encode with orientation forced to **1**.
- Format ids are `ImageFormatKey` values (the name, compared ordinal-ignore-case). `ManagedFormats` names the managed codecs. `NativeFormats` in `ChromaFx.Native` names WebP, AVIF, and JPEG XL. `Save(stream, key)` uses the last registered format's encoder. A missing key throws.
- `Animation` delays are GIF centiseconds (`GetFrameDelayCs` / `SetFrameDelayCs` / `FrameDelaysCs` / `DelayCs`); `GetFrameDelay`/`SetFrameDelay` use `TimeSpan`.
- Path `Save` / `SaveAsync` use the last registered format that accepts the extension (plugins can override built-ins), or take an `ImageFormatKey` like the stream overloads (encode then atomic replace; extension optional for codec selection). `ImageFormats.TryGetFormat` looks up by id and returns the first match.
- Meta-package injects common usings via `buildTransitive/ChromaFx.props`.
- Pack with `dotnet pack` (not on every local build).

### Migration (breaking)

These older APIs are **removed** (not obsolete). Full tables (including **0.6.5** filter renames, the **0.7.0** soft-freeze reshape, and the **0.8.0** final break batch) live in [CHANGELOG.md](CHANGELOG.md) and the [migration guide](https://chromafx.net/guide/migration.html).

| Removed | Use instead |
|---------|-------------|
| `img.Apply(...)` / `img.Apply<T>()` | `img.Mutate(c => c.Invert())` / `c.Apply(filter)` |
| `img.Process(...)` / `ImagePipeline` | `img.Mutate` / `Clone` |
| `ImageOperatorExtensions` (`BrightnessUp`, …) | `Clone`/`Mutate` + context ops |
| `img.Copy()` | `img.Clone()` |
| `img.Save(path)` → `bool` | `void` (throws) |
| `IImageFormat.Encode` → `bool` | `void` (throws) |
| `LoadAnimation(path)` | `Animation.Load(path)` |
| `FormatManager` / `Manager` | `ImageFormats.Register` |
| `IFormat` | `IImageFormat` |
| `ManagedFormats` enum (`WebP`, `Avif`, `JpegXl` included) | `ImageFormatKey`; managed ids stay on `ManagedFormats`, native ids are `NativeFormats` |
| `FileFormats` (format id holder) | `ManagedFormats` (same members; registry remains `ImageFormats`) |
| `QuantizeDitherMethod` | `DitherMethod` (Processing adaptive `Quantize`) |
| `RetroDitherMethod` | Core `OrderedDitherMethod` (Retro fixed palettes) |
| `Scale2xHelpers` / `PixelArt2xHelpers` | Fluent `Scale2x` / `Scale4x` / `Scale8x` / `Eagle` / … |
| `NativeFormats.JpegXl` | `NativeFormats.Jxl` |
| `Greyscale()` alias | `Grayscale()` |
| Public format types as the only API | Prefer `ImageFormats` / typed encoders (built-in `*Format` types are internal) |
| `Temperature` | `KelvinTint` (same Helland math; illuminant tint, not white balance). Pair with `Tint` for green↔magenta; use `WhiteBalance` / `AutoWhiteBalance` for photographic correction |
| `Color` channels `Red`/`Green`/`Blue`/`Alpha`; `IntData` | `R`/`G`/`B`/`A`; `Packed` |
| `Color.RedColor` / `Grey*` | `Color.Red` / `Gray*` |
| `Image.Buffer` / public `PixelBuffer` | `GetRowSpan` / `PixelSpan` / `Fill` |
| `Animation.Delay` / short delay APIs | `DelayCs` / `*Cs`; `GetFrameDelay`/`SetFrameDelay` → `TimeSpan` |
| Affine `Scale`; `Pixellate`; `Greyscale709`/`601`; drawing `Rectangle` | `AffineScale`; `Pixelate`; `Grayscale*`; `DrawRectangle` |
| `Rectangle.Top` / `Bottom`; `Image.Metadata` setter; `Numerics.Distance` | `MaxY` / `MinY`; `SetMetadata` / `ClearMetadata`; **internal** |

## Requirements
- .NET 10 SDK

## Documentation
Guides: [chromafx.net](https://chromafx.net) ([chromafx/chromafx-site](https://github.com/chromafx/chromafx-site)).

## Changelog
See [CHANGELOG.md](CHANGELOG.md) for notable changes.

## License
Apache 2.0 - see [LICENSE](LICENSE)

## Attribution
This project is a fork of [Structure.Sketching](https://github.com/JaCraig/Structure.Sketching),
originally developed by JaCraig under the Apache License 2.0.

Modifications and ongoing maintenance by Ho Tzin Mein (2023–2026).

## Status

NuGet **0.7.1** (gallery). Master **0.8.0-local** / 1.0-candidate. ChromaLab **v0.6.0**.

## Contributing
Contributions, bug reports, and suggestions are welcome.
