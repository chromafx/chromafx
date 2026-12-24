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

using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using ChromaFx.Core;
using ChromaFx.IO;
using ChromaFx.IO.Formats;
using ChromaFx.Native;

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

var nativeOk = NativeFormats.TryProbe(out var nativeDetail);
if (nativeOk)
    NativeFormats.EnsureRegistered();
if (!options.Json)
    Console.WriteLine($"Native codecs: {(nativeOk ? "available" : "unavailable")} ({nativeDetail})");

var targets = ImageFormats
    .Registered.Where(f => options.Formats is null || options.Formats.Contains(f.Format.Name))
    .GroupBy(f => f.Format)
    .Select(g => g.Last())
    .ToList();

var failed = false;
foreach (var path in options.Inputs)
{
    var report = Inspect(path);
    failed |= report.Error is not null || report.RoundTrips.Any(r => r.Error is not null);
    if (options.Json)
        Console.WriteLine(ToJson(report));
    else
        Print(report);
}

return failed ? 1 : 0;

FileReport Inspect(string path)
{
    var report = new FileReport { Path = path };
    try
    {
        var bytes = File.ReadAllBytes(path);
        report.FileBytes = bytes.Length;
        var header = bytes.AsSpan(0, Math.Min(bytes.Length, 512)).ToArray();
        report.Format = ImageFormats.Registered.LastOrDefault(f => f.CanDecode(header))?.Format.Name ?? "unknown";

        var sw = Stopwatch.StartNew();
        var image = Image.Load(bytes);
        report.DecodeMs = sw.Elapsed.TotalMilliseconds;
        report.Width = image.Width;
        report.Height = image.Height;
        report.Metadata = Describe(image.Metadata);

        if (ImageFormats.SupportsAnimationExtension(Path.GetExtension(path)))
        {
            var animation = Animation.Load(path);
            report.Frames = animation.Count;
            report.RepeatCount = animation.RepeatCount;
        }

        if (options.RoundTrip)
        {
            foreach (var format in targets)
                report.RoundTrips.Add(RoundTrip(image, format.Format));
        }
    }
    catch (Exception ex)
    {
        report.Error = $"{ex.GetType().Name}: {ex.Message}";
    }

    return report;
}

static RoundTripResult RoundTrip(Image image, ImageFormatKey format)
{
    var result = new RoundTripResult { Format = format.Name };
    if (format.Name == "ico" && (image.Width > 256 || image.Height > 256))
    {
        result.Skipped = "ICO entries are at most 256×256";
        return result;
    }

    try
    {
        var sw = Stopwatch.StartNew();
        var encoded = image.ToByteArray(format);
        result.EncodeMs = sw.Elapsed.TotalMilliseconds;
        result.Bytes = encoded.Length;
        var decoded = Image.Load(encoded);
        if (decoded.Width != image.Width || decoded.Height != image.Height)
        {
            result.Error = $"size changed to {decoded.Width}×{decoded.Height}";
            return result;
        }

        result.MeanAbsDiff = ImageSimilarity.MeanAbsDiff(image, decoded);
        result.Psnr = ImageSimilarity.Psnr(image, decoded);
        result.Metadata = Describe(decoded.Metadata);
    }
    catch (Exception ex)
    {
        result.Error = $"{ex.GetType().Name}: {ex.Message}";
    }

    return result;
}

static MetadataSummary Describe(ImageMetadata metadata)
{
    var icc = metadata.IccProfile;
    return new MetadataSummary
    {
        ExifBytes = metadata.Exif?.Length ?? 0,
        XmpChars = metadata.Xmp?.Length ?? 0,
        IccBytes = icc?.Length ?? 0,
        IccDescription = icc is { Length: > 0 } ? IccDescription(icc) : null,
        IccColorSpace = icc is { Length: >= 20 } ? Encoding.ASCII.GetString(icc, 16, 4).Trim() : null,
    };
}

// Reads the profile 'desc' tag: ICC v2 textDescriptionType or v4 multiLocalizedUnicodeType.
static string? IccDescription(byte[] icc)
{
    if (icc.Length < 132)
        return null;
    var span = icc.AsSpan();
    var count = BinaryPrimitives.ReadUInt32BigEndian(span[128..]);
    for (var i = 0; i < count && 132 + (i + 1) * 12 <= icc.Length; i++)
    {
        var entry = span.Slice(132 + i * 12, 12);
        if (Encoding.ASCII.GetString(entry[..4]) != "desc")
            continue;
        var offset = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[4..]);
        var size = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[8..]);
        if (offset < 0 || size < 12 || offset + size > icc.Length)
            return null;
        var tag = span.Slice(offset, size);
        var type = Encoding.ASCII.GetString(tag[..4]);
        if (type == "desc")
        {
            var length = (int)BinaryPrimitives.ReadUInt32BigEndian(tag[8..]);
            return length > 0 && 12 + length <= tag.Length
                ? Encoding.ASCII.GetString(tag.Slice(12, length)).TrimEnd('\0')
                : null;
        }

        if (type == "mluc" && tag.Length >= 28)
        {
            var recordLength = (int)BinaryPrimitives.ReadUInt32BigEndian(tag[20..]);
            var recordOffset = (int)BinaryPrimitives.ReadUInt32BigEndian(tag[24..]);
            return recordOffset + recordLength <= tag.Length
                ? Encoding.BigEndianUnicode.GetString(tag.Slice(recordOffset, recordLength)).TrimEnd('\0')
                : null;
        }

        return null;
    }

    return null;
}

static void Print(FileReport report)
{
    Console.WriteLine();
    Console.WriteLine(report.Path);
    if (report.Error is not null)
    {
        Console.WriteLine($"  error: {report.Error}");
        return;
    }

    Console.WriteLine(
        $"  {report.Format}  {report.Width}×{report.Height}  {report.FileBytes:N0} bytes  decode {report.DecodeMs:F1} ms"
    );
    if (report.Frames is { } frames)
        Console.WriteLine($"  animation: {frames} frame(s), repeat {report.RepeatCount}");
    Console.WriteLine($"  metadata: {MetadataText(report.Metadata)}");
    if (report.RoundTrips.Count == 0)
        return;

    Console.WriteLine("  round-trip:");
    foreach (var r in report.RoundTrips)
    {
        var status = r.Skipped is not null
            ? $"skip ({r.Skipped})"
            : r.Error is not null
                ? $"ERROR {r.Error}"
                : $"{r.Bytes,10:N0} B  {r.EncodeMs,7:F1} ms  {(r.MeanAbsDiff == 0 ? "lossless" : $"MAE {r.MeanAbsDiff:F2} PSNR {r.Psnr:F1} dB"),-24}  keeps {MetadataText(r.Metadata!)}";
        Console.WriteLine($"    {r.Format,-5} {status}");
    }
}

static string MetadataText(MetadataSummary m)
{
    var parts = new List<string>();
    if (m.ExifBytes > 0)
        parts.Add($"EXIF {m.ExifBytes} B");
    if (m.XmpChars > 0)
        parts.Add($"XMP {m.XmpChars} ch");
    if (m.IccBytes > 0)
        parts.Add($"ICC {m.IccBytes} B ({m.IccColorSpace}{(m.IccDescription is null ? "" : $", \"{m.IccDescription}\"")})");
    return parts.Count == 0 ? "none" : string.Join(", ", parts);
}

static string ToJson(FileReport r)
{
    var sb = new StringBuilder();
    sb.Append('{').Append("\"path\":").Append(Quote(r.Path));
    if (r.Error is not null)
        return sb.Append(",\"error\":").Append(Quote(r.Error)).Append('}').ToString();
    sb.Append(",\"format\":").Append(Quote(r.Format))
        .Append(",\"width\":").Append(r.Width)
        .Append(",\"height\":").Append(r.Height)
        .Append(",\"bytes\":").Append(r.FileBytes)
        .Append(",\"decodeMs\":").Append(Num(r.DecodeMs));
    if (r.Frames is { } frames)
        sb.Append(",\"frames\":").Append(frames).Append(",\"repeat\":").Append(r.RepeatCount);
    sb.Append(",\"metadata\":").Append(MetadataJson(r.Metadata)).Append(",\"roundTrips\":[");
    for (var i = 0; i < r.RoundTrips.Count; i++)
    {
        var t = r.RoundTrips[i];
        if (i > 0)
            sb.Append(',');
        sb.Append("{\"format\":").Append(Quote(t.Format));
        if (t.Skipped is not null)
            sb.Append(",\"skipped\":").Append(Quote(t.Skipped));
        else if (t.Error is not null)
            sb.Append(",\"error\":").Append(Quote(t.Error));
        else
            sb.Append(",\"bytes\":").Append(t.Bytes)
                .Append(",\"encodeMs\":").Append(Num(t.EncodeMs))
                .Append(",\"meanAbsDiff\":").Append(Num(t.MeanAbsDiff))
                .Append(",\"psnr\":").Append(double.IsPositiveInfinity(t.Psnr) ? "null" : Num(t.Psnr))
                .Append(",\"metadata\":").Append(MetadataJson(t.Metadata!));
        sb.Append('}');
    }

    return sb.Append("]}").ToString();
}

static string MetadataJson(MetadataSummary m) =>
    $"{{\"exifBytes\":{m.ExifBytes},\"xmpChars\":{m.XmpChars},\"iccBytes\":{m.IccBytes},\"iccColorSpace\":{(m.IccColorSpace is null ? "null" : Quote(m.IccColorSpace))},\"iccDescription\":{(m.IccDescription is null ? "null" : Quote(m.IccDescription))}}}";

static string Num(double value) => value.ToString("F3", CultureInfo.InvariantCulture);

static string Quote(string value)
{
    var sb = new StringBuilder("\"");
    foreach (var ch in value)
    {
        switch (ch)
        {
            case '"':
                sb.Append("\\\"");
                break;
            case '\\':
                sb.Append("\\\\");
                break;
            case < ' ':
                sb.Append($"\\u{(int)ch:x4}");
                break;
            default:
                sb.Append(ch);
                break;
        }
    }

    return sb.Append('"').ToString();
}

static bool TryParseArgs(string[] args, out Options options, out string error)
{
    options = new Options();
    error = "";
    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        switch (arg)
        {
            case "-h":
            case "--help":
                options.ShowHelp = true;
                break;
            case "--no-roundtrip":
                options.RoundTrip = false;
                break;
            case "--json":
                options.Json = true;
                break;
            case "--formats":
                if (i + 1 >= args.Length)
                {
                    error = "Missing value for --formats.";
                    return false;
                }

                options.Formats = args[++i]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(f => f.ToLowerInvariant())
                    .ToHashSet();
                break;
            default:
                if (arg.StartsWith('-'))
                {
                    error = $"Unknown option '{arg}'.";
                    return false;
                }

                options.Inputs.Add(arg);
                break;
        }
    }

    if (!options.ShowHelp && options.Inputs.Count == 0)
    {
        error = "At least one image path is required.";
        return false;
    }

    return true;
}

static void PrintUsage()
{
    Console.WriteLine(
        """
        FormatInspector — identify images, report metadata, and round-trip them through every codec

        Usage:
          FormatInspector <image...> [options]

        Options:
          --formats <list>   Round-trip only these format ids (e.g. png,jpeg,webp)
          --no-roundtrip     Only identify and report metadata
          --json             One JSON object per input
          -h, --help         Show this help

        Reports the detected format, size, decode time, frames (animated formats), and EXIF / XMP / ICC
        (with the ICC color space and description). Round-trips re-encode the decoded image with each
        registered encoder (including WebP / AVIF / JPEG XL when ChromaFx.Native is available), decode it
        again, and report size, MAE / PSNR, and which metadata survived.

        Exit codes: 0 = all inputs inspected, 1 = a decode or round-trip failed, 2 = usage error.
        """
    );
}

sealed class Options
{
    public bool ShowHelp { get; set; }
    public bool RoundTrip { get; set; } = true;
    public bool Json { get; set; }
    public HashSet<string>? Formats { get; set; }
    public List<string> Inputs { get; } = [];
}

sealed class FileReport
{
    public string Path { get; set; } = "";
    public string Format { get; set; } = "unknown";
    public long FileBytes { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double DecodeMs { get; set; }
    public int? Frames { get; set; }
    public int RepeatCount { get; set; }
    public MetadataSummary Metadata { get; set; } = new();
    public List<RoundTripResult> RoundTrips { get; } = [];
    public string? Error { get; set; }
}

sealed class RoundTripResult
{
    public string Format { get; set; } = "";
    public long Bytes { get; set; }
    public double EncodeMs { get; set; }
    public double MeanAbsDiff { get; set; }
    public double Psnr { get; set; }
    public MetadataSummary? Metadata { get; set; }
    public string? Skipped { get; set; }
    public string? Error { get; set; }
}

sealed class MetadataSummary
{
    public int ExifBytes { get; set; }
    public int XmpChars { get; set; }
    public int IccBytes { get; set; }
    public string? IccColorSpace { get; set; }
    public string? IccDescription { get; set; }
}
