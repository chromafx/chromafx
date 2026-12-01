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
using System.Text;

namespace ChromaFx.Processing.Terminal;

/// <summary>
/// Terminal glyph cell pixel size and height/width aspect for ASCII/ANSI art.
/// Prefers a live <c>CSI 16 t</c> probe; falls back to window/text-area reports
/// (<c>CSI 14 t</c> + <c>CSI 18 t</c>), then <see cref="DefaultCharacterAspect"/>.
/// </summary>
public static class TerminalCellMetrics
{
    /// <summary>Typical monospace cell height÷width when the terminal cannot be probed.</summary>
    public const float DefaultCharacterAspect = 2f;

    /// <summary>
    /// Extra height÷width applied to auto ASCII (not half-block ANSI). Ramp glyphs
    /// rarely fill the cell width, so uncorrected art looks taller than solid blocks
    /// on the same font. Values ≥1.1 read wide on Tabby; uncorrected (1.0) read tall.
    /// </summary>
    public const float AsciiGlyphAspectBias = 1.05f;

    private static readonly object Gate = new();
    private static float? _cachedAspect;
    private static int? _cachedCellWidthPx;
    private static int? _cachedCellHeightPx;
    private static bool _queryAttempted;

    /// <summary>
    /// Resolves <paramref name="configuredAspect"/>: positive values win; otherwise
    /// uses a cached terminal probe or <see cref="DefaultCharacterAspect"/>.
    /// </summary>
    public static float ResolveCharacterAspect(float configuredAspect)
    {
        if (configuredAspect < 0f)
            throw new ArgumentOutOfRangeException(
                nameof(configuredAspect),
                configuredAspect,
                "CharacterAspect cannot be negative."
            );
        if (configuredAspect > 0f)
            return configuredAspect;

        return GetCharacterAspectOrDefault();
    }

    /// <summary>
    /// Like <see cref="ResolveCharacterAspect"/> for ASCII ramps: when
    /// <paramref name="configuredAspect"/> is zero (auto), multiplies the cell
    /// aspect by <see cref="AsciiGlyphAspectBias"/>.
    /// </summary>
    public static float ResolveAsciiCharacterAspect(float configuredAspect)
    {
        var aspect = ResolveCharacterAspect(configuredAspect);
        if (configuredAspect > 0f)
            return aspect;
        return aspect * AsciiGlyphAspectBias;
    }

    /// <summary>
    /// Returns a probed cell aspect when available; otherwise
    /// <see cref="DefaultCharacterAspect"/>. Result is cached for the process.
    /// </summary>
    public static float GetCharacterAspectOrDefault()
    {
        EnsureProbed();
        lock (Gate)
            return _cachedAspect ?? DefaultCharacterAspect;
    }

    /// <summary>True when the last probe filled the cache with live metrics.</summary>
    public static bool HasProbedCellSize
    {
        get
        {
            EnsureProbed();
            lock (Gate)
                return _cachedCellWidthPx is > 0 && _cachedCellHeightPx is > 0;
        }
    }

    /// <summary>
    /// Last probed cell size when <see cref="HasProbedCellSize"/>; otherwise an
    /// estimate of 10×(10×aspect).
    /// </summary>
    public static bool TryGetCellSize(out int cellWidthPx, out int cellHeightPx)
    {
        EnsureProbed();
        lock (Gate)
        {
            if (_cachedCellWidthPx is int w && _cachedCellHeightPx is int h && w > 0 && h > 0)
            {
                cellWidthPx = w;
                cellHeightPx = h;
                return true;
            }

            var aspect = _cachedAspect ?? DefaultCharacterAspect;
            cellWidthPx = 10;
            cellHeightPx = Math.Max(1, (int)Math.Round(cellWidthPx * aspect));
            return false;
        }
    }

    /// <summary>Clears the cached probe result (for tests).</summary>
    internal static void ResetCache()
    {
        lock (Gate)
        {
            _cachedAspect = null;
            _cachedCellWidthPx = null;
            _cachedCellHeightPx = null;
            _queryAttempted = false;
        }
    }

    /// <summary>Seeds the cache without I/O (for tests).</summary>
    internal static void SetCachedCharacterAspect(
        float aspect,
        int cellWidthPx = 0,
        int cellHeightPx = 0
    )
    {
        if (aspect <= 0f)
            throw new ArgumentOutOfRangeException(nameof(aspect), aspect, "Must be > 0.");
        lock (Gate)
        {
            _cachedAspect = aspect;
            _cachedCellWidthPx = cellWidthPx > 0 ? cellWidthPx : null;
            _cachedCellHeightPx = cellHeightPx > 0 ? cellHeightPx : null;
            _queryAttempted = true;
        }
    }

    /// <summary>
    /// Best-effort live probe of cell height÷width. Returns false when stdin/stdout
    /// are redirected or the terminal does not answer in time.
    /// </summary>
    public static bool TryQueryCharacterAspect(out float aspect, TimeSpan timeout)
    {
        aspect = DefaultCharacterAspect;
        if (!TryQueryCellSize(out var widthPx, out var heightPx, timeout))
            return false;

        aspect = heightPx / (float)widthPx;
        return aspect is >= 0.5f and <= 8f;
    }

    /// <summary>
    /// Queries cell pixel size via <c>CSI 16 t</c>, or window÷text-area
    /// (<c>CSI 14 t</c> + <c>CSI 18 t</c>). Requires the terminal to allow those
    /// reports (e.g. Tabby with Sixel / xterm.js <c>windowOptions</c> enabled).
    /// </summary>
    public static bool TryQueryCellSize(out int cellWidthPx, out int cellHeightPx, TimeSpan timeout)
    {
        cellWidthPx = 0;
        cellHeightPx = 0;
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            return false;
        if (timeout <= TimeSpan.Zero)
            timeout = TimeSpan.FromMilliseconds(150);

        try
        {
            var input = Console.OpenStandardInput();
            var output = Console.OpenStandardOutput();

            if (TryExchange(output, input, "\u001b[16t", timeout, out var report16)
                && TryParseCellSizeReport(report16, out cellHeightPx, out cellWidthPx))
                return true;

            var slice = TimeSpan.FromMilliseconds(Math.Max(50, timeout.TotalMilliseconds / 2));
            if (
                TryExchange(output, input, "\u001b[14t", slice, out var report14)
                && TryExchange(output, input, "\u001b[18t", slice, out var report18)
                && TryParseWindowPixelReport(report14, out var winH, out var winW)
                && TryParseTextAreaReport(report18, out var rows, out var cols)
                && cols > 0
                && rows > 0
            )
            {
                cellWidthPx = Math.Max(1, winW / cols);
                cellHeightPx = Math.Max(1, winH / rows);
                return true;
            }
        }
        catch (IOException) { }
        catch (InvalidOperationException) { }
        catch (TimeoutException) { }

        cellWidthPx = 0;
        cellHeightPx = 0;
        return false;
    }

    /// <summary>Parses <c>CSI 6 ; height ; width t</c> (reply to <c>CSI 16 t</c>).</summary>
    internal static bool TryParseCellSizeReport(
        ReadOnlySpan<char> text,
        out int cellHeightPx,
        out int cellWidthPx
    ) => TryParseCsiReport(text, expectedPrefix: 6, out cellHeightPx, out cellWidthPx);

    /// <summary>Parses <c>CSI 4 ; height ; width t</c> (reply to <c>CSI 14 t</c>).</summary>
    internal static bool TryParseWindowPixelReport(
        ReadOnlySpan<char> text,
        out int windowHeightPx,
        out int windowWidthPx
    ) => TryParseCsiReport(text, expectedPrefix: 4, out windowHeightPx, out windowWidthPx);

    /// <summary>Parses <c>CSI 8 ; rows ; cols t</c> (reply to <c>CSI 18 t</c>).</summary>
    internal static bool TryParseTextAreaReport(
        ReadOnlySpan<char> text,
        out int rows,
        out int cols
    ) => TryParseCsiReport(text, expectedPrefix: 8, out rows, out cols);

    private static void EnsureProbed()
    {
        lock (Gate)
        {
            if (_queryAttempted)
                return;
            _queryAttempted = true;
        }

        if (TryQueryCellSize(out var w, out var h, TimeSpan.FromMilliseconds(150))
            && w > 0
            && h > 0)
        {
            var aspect = h / (float)w;
            if (aspect is >= 0.5f and <= 8f)
            {
                lock (Gate)
                {
                    _cachedAspect = aspect;
                    _cachedCellWidthPx = w;
                    _cachedCellHeightPx = h;
                }
            }
        }
    }

    private static bool TryParseCsiReport(
        ReadOnlySpan<char> text,
        int expectedPrefix,
        out int first,
        out int second
    )
    {
        first = 0;
        second = 0;
        if (text.IsEmpty)
            return false;

        var span = text.Trim();
        var start = span.IndexOf('[');
        if (start < 0)
            return false;
        span = span[(start + 1)..];
        var end = span.IndexOf('t');
        if (end < 0)
            return false;
        span = span[..end];

        var p0 = span.IndexOf(';');
        if (p0 < 0)
            return false;
        if (
            !int.TryParse(span[..p0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var kind)
            || kind != expectedPrefix
        )
            return false;

        span = span[(p0 + 1)..];
        var p1 = span.IndexOf(';');
        if (p1 < 0)
            return false;
        if (
            !int.TryParse(
                span[..p1],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out first
            )
            || !int.TryParse(
                span[(p1 + 1)..],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out second
            )
        )
            return false;

        return first > 0 && second > 0;
    }

    private static bool TryExchange(
        Stream output,
        Stream input,
        string query,
        TimeSpan timeout,
        out string report
    )
    {
        report = "";
        var queryBytes = Encoding.ASCII.GetBytes(query);
        output.Write(queryBytes);
        output.Flush();

        var buffer = new byte[128];
        var gathered = new byte[256];
        var gatheredLen = 0;
        var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;

        while (Environment.TickCount64 < deadline)
        {
            var remaining = (int)Math.Max(1, deadline - Environment.TickCount64);
            var read = 0;
            try
            {
                if (input.CanTimeout)
                {
                    input.ReadTimeout = Math.Min(remaining, 40);
                    read = input.Read(buffer, 0, buffer.Length);
                }
                else
                {
                    var readTask = input.ReadAsync(buffer.AsMemory(0, buffer.Length));
                    if (readTask.AsTask().Wait(Math.Min(remaining, 40)))
                        read = readTask.Result;
                    else
                    {
                        Thread.Sleep(5);
                        continue;
                    }
                }
            }
            catch (IOException)
            {
                break;
            }
            catch (AggregateException)
            {
                break;
            }

            if (read <= 0)
            {
                Thread.Sleep(5);
                continue;
            }

            if (gatheredLen + read > gathered.Length)
                break;
            Buffer.BlockCopy(buffer, 0, gathered, gatheredLen, read);
            gatheredLen += read;

            var text = Encoding.ASCII.GetString(gathered, 0, gatheredLen);
            if (text.Contains('t'))
            {
                report = text;
                return true;
            }
        }

        if (gatheredLen > 0)
        {
            report = Encoding.ASCII.GetString(gathered, 0, gatheredLen);
            return report.Contains('t');
        }

        return false;
    }
}
