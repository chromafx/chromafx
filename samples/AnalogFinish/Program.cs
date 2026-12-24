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

using System.Globalization;
using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.IO;
using ChromaFx.Processing;
using ChromaFx.Processing.Analysis;
using ChromaFx.Processing.Filters.ColorMatrix;
using ChromaFx.Processing.Filters.Drawing;
using ChromaFx.Processing.Filters.Normalization;
using ChromaFx.Processing.Filters.Overlays;
using ChromaFx.Processing.Filters.Pipelines;
using ChromaFx.Processing.Filters.Resampling;
using ChromaFx.Processing.Numerics;

if (!TryParseArgs(args, out var options, out var error))
{
    Console.Error.WriteLine(error);
    PrintUsage();
    return 2;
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
    return 2;
}

var source = Image.Load(imagePath).Clone(c => c.ResizeFitMaxEdge(options.MaxEdge, ResamplingFilter.Lanczos3));
Directory.CreateDirectory(options.OutputDir);
Console.WriteLine($"Source: {imagePath} → {source.Width}×{source.Height}");
Console.WriteLine($"Output: {options.OutputDir} (seed {options.Seed})");

// Subject estimate drives the light, the focus mask, and keeps the stamp out of the way.
var subject = ImageAnalysis.EstimateSubject(source, skinBoost: true);
Console.WriteLine(
    $"Subject: ({subject.CenterX:F2}, {subject.CenterY:F2}) confidence {subject.Confidence:F2}"
);

// Stage 1: on-camera flash aimed at the subject.
var flash = source.Clone(c =>
    c.Spotlight(0.9f, subject.CenterX, subject.CenterY, radius: 0.3f)
);
Save(flash, "01-flash");

// Stage 2: masked edits. Blur everything outside the subject (the blur still samples the subject,
// so there is no seam), then darken the top of the frame with a graduated mask.
var shortSide = Math.Min(source.Width, source.Height);
var focus = flash.Clone(c =>
    c.Apply(
            new GaussianBlur(shortSide / 160f),
            Mask.Radial(subject.CenterX, subject.CenterY, 0.18f, 0.5f).Invert()
        )
        .Apply(new Exposure(-0.8f), Mask.Linear(0.5f, 0.45f, 0.5f, 0f))
);
Save(focus, "02-focus");

// Stage 3: cheap-print finish. Warm tone, grain, dust, paper stock, and a burned-in date.
var date = options.Date.ToString(options.DateFormat, CultureInfo.InvariantCulture);
var digitHeight = Math.Max(10, shortSide / 22);
var (stampW, stampH) = DrawSevenSegment.Measure(date, digitHeight);
var margin = shortSide / 16;
var print = focus.Clone(c =>
    c.Apply(new Sepia(), 0.35f)
        .FilmGrain(0.4f, 1.2f, 0.15f, options.Seed)
        .DustAndScratches(0.6f, 0.4f, options.Seed)
        .PaperTexture(0.3f, seed: options.Seed)
        .DrawSevenSegment(
            date,
            source.Width - margin - stampW,
            source.Height - margin - stampH,
            digitHeight,
            new Color(255, 140, 26, 255),
            glow: 0.6f
        )
);
Save(print, "03-print");

// Stage 4: photocopy. Toner threshold, a paper label, and a caption in the built-in 8×8 font;
// paper texture goes on last so the label shares the same stock.
var captionScale = Math.Max(1, shortSide / 160);
var (captionW, captionH) = BitmapFonts.Classic8x8.Measure(options.Caption, captionScale);
var labelPad = 4 * captionScale;
var captionX = (source.Width - captionW) / 2;
var captionY = margin / 2 + labelPad;
var photocopy = source.Clone(c =>
    c.Toner(threshold: 0.45f, seed: options.Seed)
        .DrawRectangle(
            new Color(238, 235, 226, 255),
            true,
            new Rectangle(captionX - labelPad, captionY - labelPad, captionW + 2 * labelPad, captionH + 2 * labelPad)
        )
        .DrawText(options.Caption, BitmapFonts.Classic8x8, captionX, captionY, new Color(24, 22, 20, 255), captionScale)
        .PaperTexture(0.25f, scale: 2f, seed: options.Seed + 1)
);
Save(photocopy, "04-photocopy");

Console.WriteLine("Done.");
return 0;

void Save(Image image, string name)
{
    var path = Path.Combine(options.OutputDir, name + ".png");
    image.Save(path);
    Console.WriteLine($"  {name}.png ({image.Width}×{image.Height})");
}

static bool TryParseArgs(string[] args, out Options options, out string error)
{
    options = new Options();
    error = "";
    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        string Next(string flag)
        {
            if (i + 1 >= args.Length)
                throw new ArgumentException($"Missing value for {flag}.");
            return args[++i];
        }

        try
        {
            switch (arg)
            {
                case "-h":
                case "--help":
                    options.ShowHelp = true;
                    break;
                case "-o":
                case "--out":
                    options.OutputDir = Next(arg);
                    break;
                case "--seed":
                    options.Seed = int.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                case "--date":
                    options.Date = DateOnly.ParseExact(Next(arg), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    break;
                case "--date-format":
                    options.DateFormat = Next(arg) switch
                    {
                        "ymd" => "\\'yy MM dd",
                        "mdy" => "MM dd \\'yy",
                        "dmy" => "dd MM \\'yy",
                        var other => throw new ArgumentException($"Unknown date format '{other}' (ymd | mdy | dmy)."),
                    };
                    break;
                case "--caption":
                    options.Caption = Next(arg);
                    break;
                case "--max-edge":
                    options.MaxEdge = int.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                default:
                    if (arg.StartsWith('-'))
                        throw new ArgumentException($"Unknown option '{arg}'.");
                    if (options.ImagePath is not null)
                        throw new ArgumentException($"Unexpected argument '{arg}'.");
                    options.ImagePath = arg;
                    break;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            error = ex.Message;
            return false;
        }
    }

    if (options.MaxEdge < 64)
    {
        error = "--max-edge must be at least 64.";
        return false;
    }

    return true;
}

static void PrintUsage()
{
    Console.WriteLine(
        """
        AnalogFinish — subject-aware flash, masked focus, film dust, paper, toner, and date stamps

        Usage:
          AnalogFinish [image] [options]

        Arguments:
          image                 Photo to process (default: bundled CC0 portrait)

        Options:
          -o, --out <dir>       Output directory (default: analog-out)
          --seed <n>            Seed for grain, dust, paper, and toner (default: 1998)
          --date <yyyy-MM-dd>   Date for the seven-segment stamp (default: today)
          --date-format <fmt>   ymd | mdy | dmy (default: ymd)
          --caption <text>      Photocopy caption, printable ASCII (default: CHROMAFX)
          --max-edge <n>        Longest edge after fitting (default: 960)
          -h, --help            Show this help

        Writes 01-flash, 02-focus, 03-print, and 04-photocopy PNGs.
        """
    );
}

sealed class Options
{
    public bool ShowHelp { get; set; }
    public string? ImagePath { get; set; }
    public string OutputDir { get; set; } = "analog-out";
    public int Seed { get; set; } = 1998;
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string DateFormat { get; set; } = "\\'yy MM dd";
    public string Caption { get; set; } = "CHROMAFX";
    public int MaxEdge { get; set; } = 960;
}
