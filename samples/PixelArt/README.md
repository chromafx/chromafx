# Pixel art sample

Opt-in `ChromaFx.PixelArt` pack: EPX (`Scale2x` / `Scale3x` / `Scale4x` / `Scale8x`), HQX (`Hq2x`–`Hq4x`), Eagle / SuperEagle, SaI (`Scale2xSaI` / `Super2xSaI`), `CleanEdge`, `RotateSprite` / `CleanEdgeRotate`. This sample writes PNGs for Scale2x/3x, Hq2x/3x, Eagle / SuperEagle, both SaI variants, and `CleanEdgeRotate(45)`.

```bash
# Generated 16×16 demo sprite → PNGs under the app dir
dotnet run --project samples/PixelArt

# Upscale a file into ./out
dotnet run --project samples/PixelArt -- sprite.png -o ./out

dotnet run --project samples/PixelArt -- --help
```

Writes `00-source.png` plus one PNG per algorithm. Small sources show EPX / HQX differences best.
