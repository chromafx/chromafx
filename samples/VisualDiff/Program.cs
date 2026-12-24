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

var expectedPath = options.Expected!;
var actualPath = options.Actual!;

Image expected;
Image actual;
try
{
    expected = Image.Load(expectedPath);
    actual = Image.Load(actualPath);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 2;
}

if (expected.Width != actual.Width || expected.Height != actual.Height)
{
    Console.Error.WriteLine(
        $"Dimension mismatch: expected {expected.Width}x{expected.Height}, actual {actual.Width}x{actual.Height}."
    );
    return 2;
}

var mae = ImageSimilarity.MeanAbsDiff(expected, actual);
var psnr = ImageSimilarity.Psnr(expected, actual);
var ssim = ImageSimilarity.Ssim(expected, actual);
var meanCie76 = ColorDifference.MeanCie76(expected, actual);
var differing = ImageSimilarity.CountDifferingPixels(expected, actual);
var totalPixels = (long)expected.Width * expected.Height;
var differPct = totalPixels == 0 ? 0 : differing * 100.0 / totalPixels;

var withinMae = mae <= options.Tolerance;
var withinCie76 = options.MaxCie76 is null || meanCie76 <= options.MaxCie76.Value;
var pass = withinMae && withinCie76;

if (options.Output is not null)
{
    var diff = ImageSimilarity.CreateDiffImage(expected, actual);
    if (options.Amplify != 1)
        Amplify(diff, options.Amplify);
    diff.Save(options.Output);
}

if (options.Json)
{
    Console.WriteLine(
        $$"""
        {"expected":{{Quote(expectedPath)}},"actual":{{Quote(actualPath)}},"width":{{expected.Width}},"height":{{expected.Height}},"meanAbsDiff":{{Num(mae)}},"psnr":{{(psnr is double.PositiveInfinity ? "null" : Num(psnr))}},"ssim":{{Num(ssim)}},"meanCie76":{{Num(meanCie76)}},"differingPixels":{{differing}},"differingPercent":{{Num(differPct)}},"pass":{{pass.ToString().ToLowerInvariant()}}}
        """
    );
}
else
{
    Console.WriteLine($"Expected: {expectedPath} ({expected.Width}x{expected.Height})");
    Console.WriteLine($"Actual:   {actualPath}");
    Console.WriteLine($"MeanAbsDiff: {Num(mae)} (tolerance {Num(options.Tolerance)})");
    Console.WriteLine($"PSNR:        {(psnr is double.PositiveInfinity ? "inf" : Num(psnr))}");
    Console.WriteLine($"SSIM:        {Num(ssim)}");
    Console.WriteLine(
        $"MeanCie76:   {Num(meanCie76)}" +
        (options.MaxCie76 is { } max ? $" (max {Num(max)})" : "")
    );
    Console.WriteLine($"Differing:   {differing} pixels ({Num(differPct)}%)");
    if (options.Output is not null)
        Console.WriteLine($"Diff image:  {options.Output}");
    Console.WriteLine(pass ? "PASS" : "FAIL");
}

return pass ? 0 : 1;

static void Amplify(Image image, int factor)
{
    for (var y = 0; y < image.Height; y++)
    {
        var row = image.GetRowSpan(y);
        for (var x = 0; x < row.Length; x++)
        {
            var c = row[x];
            row[x] = new Color(
                (byte)Math.Clamp(c.R * factor, 0, 255),
                (byte)Math.Clamp(c.G * factor, 0, 255),
                (byte)Math.Clamp(c.B * factor, 0, 255),
                255
            );
        }
    }
}

static string Num(double value) => value.ToString("F4", CultureInfo.InvariantCulture);

static string Quote(string value) =>
    "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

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
                    options.Output = Next(arg);
                    break;
                case "--tolerance":
                    options.Tolerance = double.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                case "--max-cie76":
                    options.MaxCie76 = double.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                case "--amplify":
                    options.Amplify = int.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                case "--json":
                    options.Json = true;
                    break;
                default:
                    if (arg.StartsWith('-'))
                        throw new ArgumentException($"Unknown option '{arg}'.");
                    if (options.Expected is null)
                        options.Expected = arg;
                    else if (options.Actual is null)
                        options.Actual = arg;
                    else
                        throw new ArgumentException($"Unexpected argument '{arg}'.");
                    break;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            error = ex.Message;
            return false;
        }
    }

    if (!options.ShowHelp && (options.Expected is null || options.Actual is null))
    {
        error = "Two image paths are required (expected and actual).";
        return false;
    }

    if (options.Tolerance < 0 || options.Amplify <= 0)
    {
        error = "--tolerance must be >= 0 and --amplify must be positive.";
        return false;
    }

    return true;
}

static void PrintUsage()
{
    Console.WriteLine(
        """
        VisualDiff — compare two same-size images and optionally write a diff heatmap

        Usage:
          VisualDiff <expected> <actual> [options]

        Options:
          -o, --out <path>     Write amplified absolute-difference PNG here
          --tolerance <mae>    Max mean absolute RGB difference (0-255) to pass (default: 0)
          --max-cie76 <de>     Also require mean CIE76 delta-E <= <de>
          --amplify <n>        Diff-image multiplier (default: 4)
          --json               Print machine-readable stats (one JSON object)
          -h, --help           Show this help

        Exit codes: 0 = within tolerance, 1 = differs beyond tolerance, 2 = error/usage.
        """
    );
}

sealed class Options
{
    public bool ShowHelp { get; set; }
    public string? Expected { get; set; }
    public string? Actual { get; set; }
    public string? Output { get; set; }
    public double Tolerance { get; set; }
    public double? MaxCie76 { get; set; }
    public int Amplify { get; set; } = 4;
    public bool Json { get; set; }
}
