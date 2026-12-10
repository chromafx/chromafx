# Sprite animator sample

Spins a pixel-art sprite into looping animations and engine-ready sprite sheets, using the opt-in `ChromaFx.PixelArt` pack (and `ChromaFx.Native` for WebP):

1. **Rotate** each frame three ways for comparison: `RotateSprite` (RotSprite), `CleanEdgeRotate`, and Processing `Rotate` (smooth affine, shown as the "naive" baseline).
2. **Pad** frames to a shared canvas (`ResizeCanvas` centered); pixel-art rotations return the rotated bounding box, so sizes vary per angle.
3. **Save** a looping GIF per method (`Animation` + `GifEncoder`, nearest-neighbor upscale), a 1× horizontal sprite sheet PNG (frames composited with `Blend`), and a lossless animated WebP of the RotSprite spin.

```bash
# Built-in 16×16 ship → GIFs, sheets, WebP under the app dir
dotnet run --project samples/SpriteAnimator

# Your own sprite (transparent PNG), 24 frames, ×3
dotnet run --project samples/SpriteAnimator -- hero.png --frames 24 --scale 3 -o ./out

dotnet run --project samples/SpriteAnimator -- --help
```

Writes `00-sprite.png`, `spin-{rotsprite,cleanedge,naive-rotate}.gif`, matching `-sheet.png` files, and `spin-rotsprite.webp`. Each animation is reloaded to confirm the frame count. The WebP step is skipped with a hint if native binaries are missing (`native/build.sh`).

Positive angles rotate clockwise on screen for all three methods. Transparency uses a magenta key with zero alpha: the pixel-art rotations treat a fully zero empty color as "use opaque black".
