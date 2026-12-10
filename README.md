![ChromaFx — .NET image processing library](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/banner.png)

[![Build Status](https://github.com/chromafx/chromafx/actions/workflows/dotnet.yml/badge.svg)](https://github.com/chromafx/chromafx/actions)
[![NuGet](https://img.shields.io/nuget/v/ChromaFx.svg)](https://www.nuget.org/packages/ChromaFx/)
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](https://github.com/chromafx/chromafx/blob/master/LICENSE)

**Pure C# image processing for .NET 10 with zero native dependencies in the core package.**

Load, transform, and encode images without platform-specific native binaries or third-party runtime dependencies. Runs consistently across Windows, macOS, and Linux on x64 and ARM, including minimal container images and serverless runtimes.

**Photo filters**

| [![Kodachrome](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/readme/kodachrome.png)](https://chromafx.net/guide/gallery) | [![Pixelate](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/readme/pixelate.png)](https://chromafx.net/guide/gallery) | [![Edge detection](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/readme/edge-detection.png)](https://chromafx.net/guide/gallery) |
|:---:|:---:|:---:|
| Kodachrome | Pixelate | Edge detection |

**Retro palettes** (`ChromaFx.Retro`)

| [![Original](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/readme/macaw-original.png)](https://chromafx.net/guide/gallery#retro) | [![VGA 256 colors](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/readme/macaw-vga256.png)](https://chromafx.net/guide/gallery#retro) | [![EGA 16 colors](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/readme/macaw-ega16.png)](https://chromafx.net/guide/gallery#retro) | [![CGA 16 colors](https://raw.githubusercontent.com/chromafx/chromafx/master/assets/readme/macaw-cga16.png)](https://chromafx.net/guide/gallery#retro) |
|:---:|:---:|:---:|:---:|
| Original | VGA 256 colors | EGA 16 colors | CGA 16 colors |

[Filter gallery →](https://chromafx.net/guide/gallery)

## Overview

- **Zero native interop by default.** Pure managed C# targeting .NET 10. Avoids P/Invoke packaging and native runtime mismatches in slim containers and multi-arch builds.
- **Configurable decode guardrails.** Built-in limits on pixel count, dimensions, input size, and frame count reject oversized or malformed untrusted input, with per-call overrides.
- **Explicit mutation semantics.** `Mutate` modifies in place; `Clone` returns a new image. Operations compose fluently before encoding with explicit format and quality options.
- **Built-in codecs and operations.** 60+ operations covering resize, crop, color adjustments, convolution/blur/sharpen, edge detection, and drawing. Reads and writes BMP, PNG, JPEG, GIF (including animated), TGA, TIFF, and ICO, and preserves EXIF and XMP metadata in JPEG, PNG, and TIFF.
- **Optional native codecs.** WebP, AVIF, and JPEG XL (still and animated) are isolated in `ChromaFx.Native` rather than bundled into the base package.
- **Terminal and specialty output.** ASCII, ANSI, and HTML rendering and inline terminal images (Kitty, iTerm2, Sixel) are built in. Pixel-art scaling and retro palettes with dithering ship as separate packages.
- **Apache 2.0.** Licensed for commercial and open-source use.

## Quick start

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download). NuGet hosts **0.8.1**, the 1.0 API candidate; `master` heads toward **0.9 / 1.0-rc** (API freeze) (tag-only releases).

```bash
dotnet add package ChromaFx
```

```csharp
// Resize to 200x200, apply sepia, and write a JPEG at quality 85
Image.Load("photo.png")
    .Clone(ctx => ctx.Resize(200, 200).Sepia())
    .Save("thumb.jpg", new JpegEncoder { Quality = 85 });

// Render ASCII output to stdout
Console.Write(Image.Load("photo.png").ToAsciiArt(maxWidth: 60));
```

The package adds common `using` directives to your project automatically, so the ChromaFx types in the snippet need no extra imports. See the [getting started guide](https://chromafx.net/guide/getting-started) for next steps.

## Packages

| Package | Scope |
| --- | --- |
| [`ChromaFx`](https://www.nuget.org/packages/ChromaFx/) | Meta-package for standard loading, saving, and processing. |
| [`ChromaFx.PixelArt`](https://www.nuget.org/packages/ChromaFx.PixelArt/) | Pixel-art scaling algorithms (Scale2x, HQx, Eagle, CleanEdge, etc.) and sprite rotation. |
| [`ChromaFx.Retro`](https://www.nuget.org/packages/ChromaFx.Retro/) | Fixed and indexed palettes (web-safe, CGA, EGA, VGA), dithering, and procedural effects (plasma, fire). |
| [`ChromaFx.Native`](https://www.nuget.org/packages/ChromaFx.Native/) | Still and animated WebP, AVIF, and JPEG XL. Includes native libraries. |

`ChromaFx` aggregates [`ChromaFx.Core`](https://www.nuget.org/packages/ChromaFx.Core/), [`ChromaFx.IO`](https://www.nuget.org/packages/ChromaFx.IO/), and [`ChromaFx.Processing`](https://www.nuget.org/packages/ChromaFx.Processing/), which can be referenced directly to trim dependencies. The meta-package does not include the optional packages.

## Documentation & resources

* **Guides:** [processing](https://chromafx.net/guide/processing), [filters](https://chromafx.net/guide/filters), [formats & encoders](https://chromafx.net/guide/formats), [packages](https://chromafx.net/guide/packages)
* **Migrations & changes:** [migration guide](https://chromafx.net/guide/migration) and [changelog](https://github.com/chromafx/chromafx/blob/master/CHANGELOG.md)
* **Samples:** [samples](https://github.com/chromafx/chromafx/tree/master/samples) (terminal rendering, pixel-art scaling, retro EGA pipeline, sprite animation, WebP / AVIF / JPEG XL)
* **Desktop app:** [ChromaLab](https://github.com/chromafx/chromalab) ([releases](https://github.com/chromafx/chromalab/releases))
* **Benchmarks:** [ChromaFx.Benchmarks](https://github.com/chromafx/chromafx/tree/master/tests/ChromaFx.Benchmarks)

## Status

* **NuGet:** `0.8.1` (1.0 API candidate)
* **`master`:** next release (0.8.x, then 0.9 / 1.0-rc freeze)
* **ChromaLab:** `v0.6.1`

## Contributing

Issues and pull requests are tracked on [GitHub](https://github.com/chromafx/chromafx/issues).

## License & attribution

Licensed under [Apache 2.0](https://github.com/chromafx/chromafx/blob/master/LICENSE).

Forked from [Structure.Sketching](https://github.com/JaCraig/Structure.Sketching) by JaCraig (Apache 2.0). Maintained and modified by Ho Tzin Mein (2023–2026).