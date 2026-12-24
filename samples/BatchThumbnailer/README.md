# Batch thumbnailer sample

Parallel decode → aspect-fit resize → encode for whole folders, dogfooding `DecodeLimits`, EXIF orientation, metadata preservation, and the format catalog. Failures are reported per file and reflected in the exit code; one bad image never stops the batch.

```bash
# Thumbnails of everything in ./photos (max edge 320px, JPEG q85)
dotnet run --project samples/BatchThumbnailer -- ./photos --out thumbs

# Recursive, PNG out, existing files skipped unless --overwrite
dotnet run --project samples/BatchThumbnailer -- ./photos --recursive --format png -o thumbs --overwrite

# Single files, bicubic resampling, 4 workers
dotnet run --project samples/BatchThumbnailer -- a.jpg b.png --filter bicubic --jobs 4

# Help
dotnet run --project samples/BatchThumbnailer -- --help
```

| Option | Default |
|--------|---------|
| `-o` / `--out` | `thumbs` |
| `--max-edge` | `320` |
| `--format` | `jpg` (or `png`) |
| `--quality` | `85` (JPEG) |
| `--filter` | `lanczos3` (`nearest` \| `bilinear` \| `bicubic` \| `lanczos3`) |
| `--jobs` | CPU count (clamped 1–64) |
| `--recursive` | off |
| `--overwrite` | off (existing outputs are skipped) |

Directory inputs are scanned for supported image extensions; relative paths are mirrored under `--out`. Exit codes: `0` all written/skipped, `1` at least one input failed, `2` usage error.
