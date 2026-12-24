# Analog finish sample

Turns a photo into a cheap-camera print and a photocopy, dogfooding subject estimation, radial lighting, masked filters, seeded textures, seven-segment text, and the built-in 8×8 font. Everything is resolution-independent, so a `--max-edge 320` preview matches the full-size render.

```bash
# Bundled CC0 portrait → ./analog-out
dotnet run --project samples/AnalogFinish

# Your photo, fixed date stamp in month-day-year order
dotnet run --project samples/AnalogFinish -- me.jpg --date 1998-12-11 --date-format mdy -o ./out

# Different dust / grain / toner layout
dotnet run --project samples/AnalogFinish -- --seed 7 --caption "MEETING NOTES"

# Help
dotnet run --project samples/AnalogFinish -- --help
```

| Output | What it shows |
|--------|---------------|
| `01-flash.png` | `ImageAnalysis.EstimateSubject` (skin boost on) aims `Spotlight` at the subject |
| `02-focus.png` | `Apply(GaussianBlur, Mask.Radial(...).Invert())` blurs the background without a seam; `Mask.Linear` darkens the top with `Exposure` |
| `03-print.png` | `Mix`ed `Sepia`, `FilmGrain`, `DustAndScratches`, `PaperTexture`, and a glowing `DrawSevenSegment` date anchored with `DrawSevenSegment.Measure` |
| `04-photocopy.png` | `Toner` plus a paper label and caption in `BitmapFonts.Classic8x8` |

| Option | Default |
|--------|---------|
| `-o` / `--out` | `analog-out` |
| `--seed` | `1998` |
| `--date` | today (`yyyy-MM-dd`) |
| `--date-format` | `ymd` (`ymd` \| `mdy` \| `dmy`) |
| `--caption` | `CHROMAFX` (printable ASCII) |
| `--max-edge` | `960` |

The portrait is shared with `samples/RetroPipeline` (CC0; see `samples/RetroPipeline/assets/LICENSE.txt`).
