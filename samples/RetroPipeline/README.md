# Retro pipeline sample

An indie-game-style asset pipeline built from the opt-in `ChromaFx.Retro` and `ChromaFx.PixelArt` packs:

1. **Downscale** the photo to fit a retro resolution box (default 320×240), keeping aspect ratio (`Resize` with Lanczos3).
2. **Quantize** to EGA adaptive 16-of-64 colors (`EgaQuantize(EgaPaletteMode.Adaptive16)`), with optional Bayer dither.
3. **Upscale 2×** with `Hq2x` (or another pixel-art scaler via `--upscaler`), plus a nearest-neighbor reference.

```bash
# Bundled CC0 portrait → PNGs under the app dir
dotnet run --project samples/RetroPipeline

# Bayer 4×4 dither before the EGA snap, Eagle instead of Hq2x
dotnet run --project samples/RetroPipeline -- --dither bayer4 --upscaler eagle

# Compare every 2× scaler, forcing a terminal preview protocol
dotnet run --project samples/RetroPipeline -- --upscaler all --preview sixel

# Your own image, Mode 13h-ish box
dotnet run --project samples/RetroPipeline -- me.jpg --size 320x200 -o ./out

dotnet run --project samples/RetroPipeline -- --help
```

Writes `01-downscaled-WxH.png`, `02-ega16.png`, `03-ega16-nearest2x.png`, and `04-ega16-<upscaler>.png` (one per scaler with `--upscaler all`), and prints the 16 chosen palette colors as hex. In Kitty, Ghostty, WezTerm, iTerm2, or a Sixel terminal, each stage is also drawn inline at native pixel size (`--preview none` turns this off; `ansi` gives a half-block fallback). Undithered output gives flat posterized areas that edge-aware scalers (Hq2x, Eagle, CleanEdge) smooth nicely; dithered output reads more like a photo but the scalers mostly preserve the dither pattern.

The bundled portrait is CC0; see [`assets/LICENSE.txt`](assets/LICENSE.txt).
