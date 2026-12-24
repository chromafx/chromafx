# Visual diff sample

Compares two same-size images with `ImageSimilarity` (mean absolute difference, PSNR, SSIM, differing-pixel count) and `ColorDifference.MeanCie76`, and can write an amplified absolute-difference heatmap. Meant for golden-image / regression checks in scripts and CI.

```bash
# Exact comparison + diff heatmap
dotnet run --project samples/VisualDiff -- expected.png actual.png -o diff.png

# CI gate: pass when MeanAbsDiff <= 1.5 and mean CIE76 <= 2.3
dotnet run --project samples/VisualDiff -- expected.png actual.png --tolerance 1.5 --max-cie76 2.3

# Machine-readable stats
dotnet run --project samples/VisualDiff -- expected.png actual.png --json

# Help
dotnet run --project samples/VisualDiff -- --help
```

| Option | Default |
|--------|---------|
| `-o` / `--out` | none (no diff image written) |
| `--tolerance` | `0` (exact) |
| `--max-cie76` | none (not gated) |
| `--amplify` | `4` |
| `--json` | off |

Exit codes: `0` within tolerance, `1` differs beyond tolerance, `2` error (including dimension mismatch). Alpha is ignored by the metrics, matching `ImageSimilarity`.
