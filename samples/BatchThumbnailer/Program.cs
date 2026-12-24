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
using ChromaFx.IO;
using ChromaFx.IO.Encoders;
using ChromaFx.Processing;
using ChromaFx.Processing.Filters.Resampling;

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

var supportedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".tga", ".ico", ".webp", ".avif", ".jxl"
};
var inputs = new List<(string Source, string Relative)>();
foreach (var path in options.Inputs)
{
    if (File.Exists(path))
    {
        inputs.Add((path, Path.GetFileName(path)));
    }
    else if (Directory.Exists(path))
    {
        var search = options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        foreach (var file in Directory.EnumerateFiles(path, "*.*", search))
        {
            if (supportedExtensions.Contains(Path.GetExtension(file)))
                inputs.Add((file, Path.GetRelativePath(path, file)));
        }
    }
    else
    {
        Console.Error.WriteLine($"Input not found: {path}");
        return 2;
    }
}

if (inputs.Count == 0)
{
    Console.Error.WriteLine("No supported images found in the given inputs.");
    return 2;
}

Directory.CreateDirectory(options.OutputDir);
var limits = DecodeLimits.SafeDefault.With(maxPixels: 64_000_000);
IImageEncoder encoder = options.Format == "png"
    ? new PngEncoder()
    : new JpegEncoder { Quality = options.Quality };

var done = 0;
var skipped = 0;
var failed = 0;
var errors = new List<string>();
var gate = new object();

Console.WriteLine(
    $"Thumbnails: {inputs.Count} input(s) -> {options.OutputDir} " +
    $"(max edge {options.MaxEdge}, {options.Format}, filter {options.FilterName})"
);

Parallel.ForEach(
    inputs,
    new ParallelOptions { MaxDegreeOfParallelism = options.Jobs },
    input =>
    {
        var relative = Path.ChangeExtension(input.Relative, options.Format);
        var outputPath = Path.GetFullPath(Path.Combine(options.OutputDir, relative));
        try
        {
            if (!options.Overwrite && File.Exists(outputPath))
            {
                Interlocked.Increment(ref skipped);
                Console.WriteLine($"skip (exists): {relative}");
                return;
            }

            if (string.Equals(outputPath, Path.GetFullPath(input.Source), StringComparison.Ordinal))
                throw new InvalidOperationException("Output path equals input path; refusing to overwrite the source.");

            var source = Image.Load(input.Source, limits);
            var thumb = source.Clone(c => c.ResizeFitMaxEdge(options.MaxEdge, options.Filter));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            thumb.Save(outputPath, encoder);
            Interlocked.Increment(ref done);
            Console.WriteLine($"ok: {relative} ({source.Width}x{source.Height} -> {thumb.Width}x{thumb.Height})");
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref failed);
            lock (gate)
            {
                errors.Add($"{input.Source}: {ex.Message}");
            }
        }
    }
);

Console.WriteLine($"Done: {done} written, {skipped} skipped, {failed} failed.");
foreach (var line in errors)
    Console.Error.WriteLine($"error: {line}");
return failed == 0 ? 0 : 1;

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
                case "--max-edge":
                    options.MaxEdge = int.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                case "--format":
                {
                    var format = Next(arg).ToLowerInvariant();
                    if (format is not ("jpg" or "jpeg" or "png"))
                        throw new ArgumentException($"Unsupported --format '{format}' (use jpg or png).");
                    options.Format = format == "jpeg" ? "jpg" : format;
                    break;
                }
                case "--quality":
                    options.Quality = int.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                case "--filter":
                {
                    var name = Next(arg).ToLowerInvariant();
                    (options.Filter, options.FilterName) = name switch
                    {
                        "nearest" => (ResamplingFilter.NearestNeighbor, name),
                        "bilinear" => (ResamplingFilter.Bilinear, name),
                        "bicubic" => (ResamplingFilter.Bicubic, name),
                        "lanczos3" => (ResamplingFilter.Lanczos3, name),
                        _ => throw new ArgumentException($"Unsupported --filter '{name}'.")
                    };
                    break;
                }
                case "--jobs":
                    options.Jobs = int.Parse(Next(arg), CultureInfo.InvariantCulture);
                    break;
                case "--recursive":
                    options.Recursive = true;
                    break;
                case "--overwrite":
                    options.Overwrite = true;
                    break;
                default:
                    if (arg.StartsWith('-'))
                        throw new ArgumentException($"Unknown option '{arg}'.");
                    options.Inputs.Add(arg);
                    break;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            error = ex.Message;
            return false;
        }
    }

    if (options.Inputs.Count == 0 && !options.ShowHelp)
    {
        error = "At least one input file or directory is required.";
        return false;
    }

    if (options.MaxEdge <= 0)
    {
        error = "--max-edge must be positive.";
        return false;
    }

    if (options.Quality is < 1 or > 100)
    {
        error = "--quality must be 1-100.";
        return false;
    }

    options.Jobs = Math.Clamp(options.Jobs, 1, 64);
    return true;
}

static void PrintUsage()
{
    Console.WriteLine(
        """
        BatchThumbnailer — parallel decode/resize/encode thumbnails

        Usage:
          BatchThumbnailer <input...> [options]

        Arguments:
          input            Image files and/or directories (directories are scanned
                           for supported extensions)

        Options:
          -o, --out <dir>  Output directory (default: thumbs)
          --max-edge <n>   Longest edge in pixels, aspect preserved (default: 320)
          --format <fmt>   jpg or png (default: jpg)
          --quality <1-100> JPEG quality (default: 85)
          --filter <name>  nearest | bilinear | bicubic | lanczos3 (default: lanczos3)
          --jobs <n>       Parallel workers (default: CPU count)
          --recursive      Recurse into input directories
          --overwrite      Replace existing outputs (default: skip)
          -h, --help       Show this help

        Exit codes: 0 = all written/skipped, 1 = at least one input failed, 2 = usage error.
        """
    );
}

sealed class Options
{
    public List<string> Inputs { get; } = [];
    public bool ShowHelp { get; set; }
    public string OutputDir { get; set; } = "thumbs";
    public int MaxEdge { get; set; } = 320;
    public string Format { get; set; } = "jpg";
    public int Quality { get; set; } = 85;
    public ResamplingFilter Filter { get; set; } = ResamplingFilter.Lanczos3;
    public string FilterName { get; set; } = "lanczos3";
    public int Jobs { get; set; } = Environment.ProcessorCount;
    public bool Recursive { get; set; }
    public bool Overwrite { get; set; }
}
