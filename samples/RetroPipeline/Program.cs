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
using ChromaFx.Core.Quantization;
using ChromaFx.IO;
using ChromaFx.IO.Formats;
using ChromaFx.PixelArt;
using ChromaFx.Processing;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Terminal;
using ChromaFx.Retro;
using ChromaFx.Retro.Filters;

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

var imagePath = options.ImagePath ?? Path.Combine(AppContext.BaseDirectory, "assets", "wayuu-portrait.jpg");
if (!File.Exists(imagePath))
{
    Console.Error.WriteLine($"Image not found: {imagePath}");
    return 1;
}

var source = Image.Load(imagePath);
Directory.CreateDirectory(options.OutputDir);
Console.WriteLine($"Source: {imagePath} ({source.Width}×{source.Height})");
Console.WriteLine($"Output: {options.OutputDir}");

var preview = ResolvePreview(options.Preview);
Console.WriteLine($"Preview: {preview?.ToString() ?? "off"}");

// Stage 1: fit inside the target resolution, keeping aspect ratio (never upscale here).
var (lowW, lowH) = FitWithin(source.Width, source.Height, options.MaxWidth, options.MaxHeight);
var lowRes = source.Clone(c => c.Resize(lowW, lowH, ResamplingFilter.Lanczos3));
Save(lowRes, $"01-downscaled-{lowW}x{lowH}");

// Stage 2: EGA adaptive 16-of-64 palette.
var ega = lowRes.Clone(c => c.EgaQuantize(EgaPaletteMode.Adaptive16, options.Dither, options.Strength));
Save(ega, "02-ega16");
PrintPalette(ega);

// Stage 3: 2× pixel-art upscale (nearest neighbor first as the "raw pixels" reference).
Save(ega.Clone(c => c.Resize(lowW * 2, lowH * 2, ResamplingFilter.NearestNeighbor)), "03-ega16-nearest2x");
foreach (var (name, apply) in Upscalers())
{
    if (options.Upscaler != "all" && options.Upscaler != name)
        continue;
    Save(ega.Clone(apply), $"04-ega16-{name}");
}

Console.WriteLine("Done.");
return 0;

void Save(Image image, string name)
{
    var path = Path.Combine(options.OutputDir, $"{name}.png");
    image.Save(path);
    Console.WriteLine($"  {Path.GetFileName(path)} ({image.Width}×{image.Height})");
    if (preview is { } protocol)
        Preview(image, protocol);
}

// Images are drawn at native pixel size so the 1×/2× pixels stay crisp (no terminal rescale).
static void Preview(Image image, TerminalImageProtocol protocol)
{
    switch (protocol)
    {
        case TerminalImageProtocol.Kitty:
            Console.Write(KittyGraphics.FromPng(image.ToByteArray(ManagedFormats.Png)));
            break;
        case TerminalImageProtocol.ITerm2:
            Console.Write(ITerm2InlineImage.FromPng(image.ToByteArray(ManagedFormats.Png)));
            break;
        case TerminalImageProtocol.Sixel:
            Console.Write(SixelGraphics.FromImage(image));
            break;
        default:
            Console.Write(
                image.ToAnsiArt(new AnsiArtOptions { MaxWidth = Console.IsOutputRedirected ? 100 : Math.Min(Console.WindowWidth, 100) })
            );
            break;
    }

    Console.WriteLine();
}

static TerminalImageProtocol? ResolvePreview(string mode) =>
    mode switch
    {
        "kitty" => TerminalImageProtocol.Kitty,
        "iterm2" => TerminalImageProtocol.ITerm2,
        "sixel" => TerminalImageProtocol.Sixel,
        "ansi" => TerminalImageProtocol.AnsiArt,
        "auto" when !Console.IsOutputRedirected => TerminalImageCapabilities.Detect().Preferred switch
        {
            var p and (TerminalImageProtocol.Kitty or TerminalImageProtocol.ITerm2 or TerminalImageProtocol.Sixel)
                => p,
            _ => null,
        },
        _ => null,
    };

static (int Width, int Height) FitWithin(int width, int height, int maxWidth, int maxHeight)
{
    var scale = Math.Min(1.0, Math.Min((double)maxWidth / width, (double)maxHeight / height));
    return (
        Math.Max(1, (int)Math.Round(width * scale)),
        Math.Max(1, (int)Math.Round(height * scale))
    );
}

static void PrintPalette(Image image)
{
    var colors = new SortedSet<uint>();
    for (var y = 0; y < image.Height; y++)
    {
        foreach (var pixel in image.GetRowSpan(y))
            colors.Add(((uint)pixel.R << 16) | ((uint)pixel.G << 8) | pixel.B);
    }

    Console.WriteLine($"  palette ({colors.Count} colors): {string.Join(' ', colors.Select(c => $"#{c:X6}"))}");
}

static IEnumerable<(string Name, Action<IImageProcessingContext> Apply)> Upscalers() =>
    [
        ("scale2x", c => c.Scale2x()),
        ("hq2x", c => c.Hq2x()),
        ("eagle", c => c.Eagle()),
        ("supereagle", c => c.SuperEagle()),
        ("2xsai", c => c.Scale2xSaI()),
        ("super2xsai", c => c.Super2xSaI()),
        ("cleanedge", c => c.CleanEdge(scale: 2)),
    ];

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
                case "--size":
                    var parts = value.Split('x', 'X');
                    if (
                        parts.Length != 2
                        || !int.TryParse(parts[0], out var w)
                        || !int.TryParse(parts[1], out var h)
                        || w < 16
                        || h < 16
                        || w > 1920
                        || h > 1080
                    )
                    {
                        error = $"Invalid --size: {value} (use WxH, e.g. 320x240).";
                        return false;
                    }
                    options.MaxWidth = w;
                    options.MaxHeight = h;
                    break;
                case "--dither":
                    switch (value)
                    {
                        case "none":
                            options.Dither = OrderedDitherMethod.None;
                            break;
                        case "bayer4":
                            options.Dither = OrderedDitherMethod.Bayer4x4;
                            break;
                        case "bayer8":
                            options.Dither = OrderedDitherMethod.Bayer8x8;
                            break;
                        default:
                            error = $"Invalid --dither: {value} (use none, bayer4, bayer8).";
                            return false;
                    }
                    break;
                case "--strength":
                    if (!float.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var s) || s < 0f || s > 1f)
                    {
                        error = $"Invalid --strength: {value} (use 0–1).";
                        return false;
                    }
                    options.Strength = s;
                    break;
                case "--upscaler":
                    if (value != "all" && !Upscalers().Any(u => u.Name == value))
                    {
                        error = $"Invalid --upscaler: {value} (use all, {string.Join(", ", Upscalers().Select(u => u.Name))}).";
                        return false;
                    }
                    options.Upscaler = value;
                    break;
                case "--preview":
                    if (value is not ("auto" or "kitty" or "iterm2" or "sixel" or "ansi" or "none"))
                    {
                        error = $"Invalid --preview: {value} (use auto, kitty, iterm2, sixel, ansi, none).";
                        return false;
                    }
                    options.Preview = value;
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
        RetroPipeline — photo → low-res → EGA 16 colors → 2× pixel-art upscale

        Usage:
          dotnet run --project samples/RetroPipeline -- [image] [options]

        Arguments:
          image                 Optional source image. Omit to use the bundled CC0 portrait.

        Options:
          -o, --out <dir>       Output directory (default ./retro-out under the app dir)
          --size <WxH>          Box to fit inside, aspect ratio kept (default 320x240)
          --dither <mode>       none | bayer4 | bayer8 before the EGA snap (default none)
          --strength <n>        Dither strength 0–1 (default 0.5)
          --upscaler <name>     hq2x | scale2x | eagle | supereagle | 2xsai | super2xsai | cleanedge | all
                                (default hq2x; all writes one PNG per scaler for comparison)
          --preview <mode>      auto | kitty | iterm2 | sixel | ansi | none — draw each stage inline
                                (default auto: Kitty/iTerm2/Sixel when detected, else off)
          -h, --help            Show this help

        Examples:
          dotnet run --project samples/RetroPipeline
          dotnet run --project samples/RetroPipeline -- --dither bayer4 --upscaler eagle
          dotnet run --project samples/RetroPipeline -- --upscaler all --preview sixel
          dotnet run --project samples/RetroPipeline -- me.jpg --size 320x200 -o ./out
        """
    );
}

sealed class SampleOptions
{
    public string? ImagePath { get; set; }
    public string OutputDir { get; set; } = "";
    public int MaxWidth { get; set; } = 320;
    public int MaxHeight { get; set; } = 240;
    public OrderedDitherMethod Dither { get; set; } = OrderedDitherMethod.None;
    public float Strength { get; set; } = 0.5f;
    public string Upscaler { get; set; } = "hq2x";
    public string Preview { get; set; } = "auto";
    public bool ShowHelp { get; set; }

    public static SampleOptions CreateDefaults() =>
        new() { OutputDir = Path.Combine(AppContext.BaseDirectory, "retro-out") };
}
