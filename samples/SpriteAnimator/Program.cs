/*
 * Copyright 2026 Ho Tzin Mein
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.IO;
using ChromaFx.IO.Encoders;
using ChromaFx.Native.Encoders;
using ChromaFx.PixelArt;
using ChromaFx.Processing;
using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Numerics;

// RotateSprite / CleanEdgeRotate turn a fully zero (transparent black) empty color into
// opaque black, so the transparent key needs a non-zero RGB.
var clear = new Color(255, 0, 255, 0);

if (!TryParseArgs(args, out var options, out var error))
{
    Console.Error.WriteLine(error);
    PrintUsage();
    return 1;
}

if (options.ShowHelp)
{
    PrintUsage();
    return 0;
}

Image sprite;
if (options.ImagePath is null)
{
    sprite = CreateDemoSprite(clear);
}
else if (File.Exists(options.ImagePath))
{
    sprite = Image.Load(options.ImagePath);
}
else
{
    Console.Error.WriteLine($"Image not found: {options.ImagePath}");
    return 1;
}

Directory.CreateDirectory(options.OutputDir);
Console.WriteLine(
    $"Sprite: {options.ImagePath ?? "demo ship"} ({sprite.Width}×{sprite.Height}), {options.Frames} frames, ×{options.Scale}, {options.DelayCs}cs/frame"
);
Console.WriteLine($"Output: {options.OutputDir}");
Save(Upscale(sprite, options.Scale), "00-sprite.png");

var angles = Enumerable.Range(0, options.Frames).Select(i => 360f * i / options.Frames).ToArray();

// Pixel-art rotations return the rotated bounding box, so frame sizes vary; pad to a shared canvas.
var rotSprite = angles.Select(a => sprite.Clone(c => c.RotateSprite(a, clear))).ToList();
var cleanEdge = angles.Select(a => sprite.Clone(c => c.CleanEdgeRotate(a, clear))).ToList();
var canvasW = rotSprite.Concat(cleanEdge).Max(f => f.Width);
var canvasH = rotSprite.Concat(cleanEdge).Max(f => f.Height);
Console.WriteLine($"  canvas {canvasW}×{canvasH} (largest rotated bounds)");

var padded = sprite.Clone(c => c.ResizeCanvas(canvasW, canvasH, ResizeAnchor.Center));
var naive = angles.Select(a => padded.Clone(c => c.Rotate(a))).ToList();

var variants = new (string Name, List<Image> Frames)[]
{
    ("rotsprite", rotSprite.Select(f => Pad(f, canvasW, canvasH)).ToList()),
    ("cleanedge", cleanEdge.Select(f => Pad(f, canvasW, canvasH)).ToList()),
    ("naive-rotate", naive),
};

foreach (var (name, frames) in variants)
{
    var animation = new Animation(frames.Select(f => Upscale(f, options.Scale)), options.DelayCs)
    {
        RepeatCount = 0,
    };
    SaveAnimation(animation, $"spin-{name}.gif", new GifEncoder());
    Save(SpriteSheet(frames, canvasW, canvasH), $"spin-{name}-sheet.png");
}

var webp = new Animation(variants[0].Frames.Select(f => Upscale(f, options.Scale)), options.DelayCs)
{
    RepeatCount = 0,
};
try
{
    SaveAnimation(webp, "spin-rotsprite.webp", new WebPEncoder { Lossless = true });
}
catch (Exception ex)
{
    Console.Error.WriteLine($"  spin-rotsprite.webp skipped: {ex.Message}");
    Console.Error.WriteLine("  Build native binaries first: native/build.sh");
}

Console.WriteLine("Done.");
return 0;

void Save(Image image, string fileName)
{
    var path = Path.Combine(options.OutputDir, fileName);
    image.Save(path);
    Console.WriteLine($"  {fileName} ({image.Width}×{image.Height})");
}

void SaveAnimation(Animation animation, string fileName, IAnimationEncoder encoder)
{
    var path = Path.Combine(options.OutputDir, fileName);
    animation.Save(path, encoder);
    var reloaded = Animation.Load(path);
    Console.WriteLine(
        $"  {fileName} ({animation[0].Width}×{animation[0].Height}, {reloaded.Count} frames, {new FileInfo(path).Length:N0} bytes)"
    );
}

static Image Pad(Image frame, int width, int height) =>
    frame.Width == width && frame.Height == height
        ? frame
        : frame.Clone(c => c.ResizeCanvas(width, height, ResizeAnchor.Center));

static Image Upscale(Image image, int scale) =>
    scale == 1
        ? image
        : image.Clone(c => c.Resize(image.Width * scale, image.Height * scale, ResamplingFilter.NearestNeighbor));

static Image SpriteSheet(IReadOnlyList<Image> frames, int cellW, int cellH)
{
    var sheet = new Image(cellW * frames.Count, cellH);
    for (var i = 0; i < frames.Count; i++)
        sheet.Mutate(c => c.Apply(new Blend(frames[i], 1f), new Rectangle(i * cellW, 0, cellW, cellH)));
    return sheet;
}

static Image CreateDemoSprite(Color clear)
{
    string[] rows =
    [
        ".......KK.......",
        "......KBBK......",
        "......KCCK......",
        ".....KBCCBK.....",
        ".....KBCCBK.....",
        "....KBBBBBBK....",
        "...KBBRBBRBBK...",
        "..KBBBRBBRBBBK..",
        ".KBBBBBBBBBBBBK.",
        "KBBKKBBBBBBKKBBK",
        "KBK..KBBBBK..KBK",
        "KK...KBBBBK...KK",
        "......KOOK......",
        "......OYYO......",
        ".......YY.......",
        "................",
    ];

    var image = new Image(rows[0].Length, rows.Length);
    for (var y = 0; y < rows.Length; y++)
    {
        var row = image.GetRowSpan(y);
        for (var x = 0; x < rows[y].Length; x++)
        {
            row[x] = rows[y][x] switch
            {
                'K' => new Color(34, 32, 52),
                'B' => new Color(91, 110, 225),
                'C' => new Color(95, 205, 228),
                'R' => new Color(217, 87, 99),
                'O' => new Color(223, 113, 38),
                'Y' => new Color(251, 242, 54),
                _ => clear,
            };
        }
    }

    return image;
}

static bool TryParseArgs(string[] args, out SampleOptions options, out string? error)
{
    options = SampleOptions.CreateDefaults();
    error = null;

    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        if (arg is "-h" or "--help")
        {
            options.ShowHelp = true;
            return true;
        }

        if (arg.StartsWith('-'))
        {
            if (i + 1 >= args.Length)
            {
                error = $"Missing value for {arg}.";
                return false;
            }

            var value = args[++i];
            switch (arg)
            {
                case "-o" or "--out":
                    options.OutputDir = Path.GetFullPath(value);
                    break;
                case "--frames":
                    if (!int.TryParse(value, out var frames) || frames < 2 || frames > 360)
                    {
                        error = $"Invalid --frames: {value} (use 2–360).";
                        return false;
                    }
                    options.Frames = frames;
                    break;
                case "--scale":
                    if (!int.TryParse(value, out var scale) || scale < 1 || scale > 16)
                    {
                        error = $"Invalid --scale: {value} (use 1–16).";
                        return false;
                    }
                    options.Scale = scale;
                    break;
                case "--delay":
                    if (!short.TryParse(value, out var delay) || delay < 1)
                    {
                        error = $"Invalid --delay: {value} (centiseconds, ≥ 1).";
                        return false;
                    }
                    options.DelayCs = delay;
                    break;
                default:
                    error = $"Unknown option: {arg}";
                    return false;
            }

            continue;
        }

        if (options.ImagePath is not null)
        {
            error = $"Unexpected argument: {arg}";
            return false;
        }

        options.ImagePath = Path.GetFullPath(arg);
    }

    return true;
}

static void PrintUsage()
{
    Console.WriteLine(
        """
        SpriteAnimator — spin a pixel-art sprite into GIF / WebP animations and a sprite sheet

        Usage:
          dotnet run --project samples/SpriteAnimator -- [sprite] [options]

        Arguments:
          sprite                Optional sprite PNG (transparent background works best).
                                Omit for a built-in 16×16 ship.

        Options:
          -o, --out <dir>       Output directory (default ./sprite-out under the app dir)
          --frames <n>          Frames per full turn (default 16)
          --scale <n>           Nearest-neighbor upscale for the animations (default 4)
          --delay <cs>          Frame delay in centiseconds (default 6)
          -h, --help            Show this help

        Examples:
          dotnet run --project samples/SpriteAnimator
          dotnet run --project samples/SpriteAnimator -- hero.png --frames 24 --scale 3 -o ./out
        """
    );
}

sealed class SampleOptions
{
    public string? ImagePath { get; set; }
    public string OutputDir { get; set; } = "";
    public int Frames { get; set; } = 16;
    public int Scale { get; set; } = 4;
    public short DelayCs { get; set; } = 6;
    public bool ShowHelp { get; set; }

    public static SampleOptions CreateDefaults() =>
        new() { OutputDir = Path.Combine(AppContext.BaseDirectory, "sprite-out") };
}
