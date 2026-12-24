# Format inspector sample

Identifies images, reports their metadata, and round-trips each one through every registered encoder, dogfooding the format catalog (`ImageFormats.Registered`, `CanDecode`), still metadata (EXIF / XMP / ICC), the ICC-to-sRGB decode path, animation probing, and `ChromaFx.Native` WebP / AVIF / JPEG XL when the binaries are present (`native/build.sh`).

```bash
# Inspect and round-trip through every codec
dotnet run --project samples/FormatInspector -- photo.jpg anim.gif

# Only a few codecs, machine-readable output
dotnet run --project samples/FormatInspector -- photo.png --formats png,webp,avif --json

# Identify only
dotnet run --project samples/FormatInspector -- ./scans/*.tif --no-roundtrip

# Help
dotnet run --project samples/FormatInspector -- --help
```

Per input it prints the sniffed format, dimensions, file size, decode time, frame count for animated formats, and EXIF / XMP / ICC sizes (with the ICC color space and `desc` text). Each round-trip reports encoded size, encode time, `lossless` or MAE / PSNR against the decoded source, and which metadata survived.

Reading the metadata column:

- Pixels are sRGB by contract. A matrix/TRC RGB profile such as Display P3 or Adobe RGB is converted to sRGB on decode and then cleared, and an sRGB profile is cleared without touching pixels, so both report `ICC` as absent.
- LUT-based or CMYK profiles pass through untouched and are re-embedded by PNG, JPEG, TIFF, and WebP.
- BMP, GIF, TGA, and ICO carry no metadata.

| Option | Default |
|--------|---------|
| `--formats` | all registered (comma-separated ids, e.g. `png,jpeg,webp`) |
| `--no-roundtrip` | off |
| `--json` | off (one JSON object per input when on) |

ICO round-trips are skipped above 256×256. Exit codes: `0` all inputs inspected, `1` a decode or round-trip failed, `2` usage error.
