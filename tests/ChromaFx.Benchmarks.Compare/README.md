# ChromaFx.Benchmarks.Compare

Opt-in peer comparisons (ChromaFx vs [ImageSharp](https://github.com/SixLabors/ImageSharp) **2.1.x**). **Not in CI.** Smoke/regression benches live in `tests/ChromaFx.Benchmarks`.

Further perf closing vs ImageSharp is **parked until after 1.0** (Flip V row-swap was the last pre-1.0 pass). This project stays for fair coverage and ratios.

## ImageSharp version

Pinned to **2.1.x** (Apache-2.0) so Release builds need no Six Labors license file. ImageSharp **3.2+ / 4.x** require a build-time `sixlabors.lic` (assembly-scoped community keys are free for OSS — register `ChromaFx.Benchmarks.Compare` at [licensing.sixlabors.com](https://licensing.sixlabors.com), then bump the package).

## Run

From the `chromafx` repo root:

```bash
dotnet run -c Release --project tests/ChromaFx.Benchmarks.Compare -- --list flat
dotnet run -c Release --project tests/ChromaFx.Benchmarks.Compare -- --filter '*'
dotnet run -c Release --project tests/ChromaFx.Benchmarks.Compare -- --filter *Compare.Resize*
# RGB parity vs ImageSharp (opaque gradients; not a bench)
dotnet run -c Release --project tests/ChromaFx.Benchmarks.Compare -- --fairness-probe
```

Categories: `Compare`, `Compare.Resize`, `Compare.Jpeg`, `Compare.Png`, `Compare.Blur`, `Compare.Transform`, `Compare.Color`, `Compare.Effects`. ImageSharp methods are `[Baseline]` (declared first). Prefer **one category per process** with `InProcessEmitToolchain` (host .NET 11 roll-forward): Fx Gen2 traffic can inflate a later ImageSharp baseline in the same process.

## Fairness notes

Harness: matching opaque gradients; benchmarks **return a consumed value** so work is not DCE’d. In-place filters use **restore → mutate** (no per-iter Fx heap `Clone` vs ImageSharp pooled `Clone`).

| Bench | Match | Notes |
|-------|--------|--------|
| Resize NN | 2000²→400² | Fx `CreateFrom` vs IS clone+Mutate |
| Resize Bilinear | 512²→256² | Fx `Bilinear` vs IS `Triangle`; **speed peer** |
| Resize Bicubic / Lanczos3 | 512²→256² | CreateFrom vs clone+Mutate; **speed peers** (kernels differ — probe MAE ~3–4) |
| JPEG encode | Q90, **explicit 4:2:0**, 512² | Fx `Subsample=Ratio420`; IS `ColorType=YCbCrRatio420` |
| JPEG decode | Shared Q90 4:2:0 bytes | Encoded once with IS in setup |
| PNG encode | 512², library defaults | Fx has no compression-level API yet; IS `DefaultCompression` |
| PNG decode | Shared default PNG bytes | Encoded once with IS in setup |
| Gaussian blur | 512², σ=3, radius ⌈3σ⌉ | Restore+blur; RGBA. Probe **100%** RGB exact |
| Box blur | 512², Fx size 5 ≡ IS radius 2 | Restore+blur; probe ~**97.7%** exact |
| Flip H / V | 512² | Restore+flip; probe **100%** exact |
| Invert | 512² | Restore+invert; probe **100%** exact |
| Grayscale BT.709 | 512² | Fx `Grayscale709` vs IS `Bt709`; probe ~50% exact (rounding, MAE ~0.5) |
| Hue +45° | 512² | Degrees twin; **speed peer** (matrices differ — probe MAE ~8) |
| OilPaint | 512², levels=20 | Fx `r=3` vs IS `brushSize=7` (2r+1); **speed peer** |

Deferred until APIs align: matrix `Sharpen` vs IS `GaussianSharpen`; Fx same-canvas `Rotate(degrees)` vs IS canvas-expand / `RotateMode`. Brightness/Contrast param scales differ — no peer yet.

Do not commit `BenchmarkDotNet.Artifacts/`.
