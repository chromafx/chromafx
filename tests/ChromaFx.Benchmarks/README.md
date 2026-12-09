# ChromaFx.Benchmarks

BenchmarkDotNet smoke suite for Processing filters, managed codecs, ImageSimilarity, and opt-in Retro/PixelArt packs. Not run in CI.

Peer comparisons vs ImageSharp: [`../ChromaFx.Benchmarks.Compare`](../ChromaFx.Benchmarks.Compare/).

## Run

From the `chromafx` repo root:

```bash
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --list flat
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter '*'
```

Filter by category (BDN job filter matches type/method/category names):

```bash
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter *Filters*
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter *Codecs*
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter *Similarity*
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter *Retro*
dotnet run -c Release --project tests/ChromaFx.Benchmarks -- --filter *PixelArt*
```

Categories: `Filters`, `Codecs`, `Similarity`, `Baselines`, `Retro`, `PixelArt`.

System.Drawing baseline methods on Resize/Crop are Windows-only (`[OperatingSystemsFilter]`).

Repo-wide `<RollForward>Major</RollForward>` covers newer runtimes locally; CI pins .NET 10. The shared `Config` uses BenchmarkDotNet’s in-process toolchain (avoids out-of-process SDK moniker issues on newer hosts).

Do not commit `BenchmarkDotNet.Artifacts/`.
