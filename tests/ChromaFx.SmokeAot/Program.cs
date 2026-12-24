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

// Trim/AOT smoke: decode (bootstrap path) -> resize -> JPEG encode -> TextArt render.
// Load runs first, before any ChromaFx.IO encoder type is touched, so the Core loader
// fallback (which roots ChromaFx.IO's module initializer) is what registers formats.

using ChromaFx.Core;
using ChromaFx.IO;
using ChromaFx.IO.Encoders;
using ChromaFx.Processing;
using ChromaFx.TextArt.Terminal;

// 2x2 PNG: red, green / blue, white.
var png = Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAIAAAD91JpzAAAAEklEQVR4nGP4z8DAAMIM/4EAAB/uBfsL2WiLAAAAAElFTkSuQmCC"
);

using var input = new MemoryStream(png);
var image = Image.Load(input);
if (image.Width != 2 || image.Height != 2)
    return Fail($"unexpected decoded size {image.Width}x{image.Height}");

var resized = image.Clone(ctx => ctx.Resize(4, 4));
using var output = new MemoryStream();
resized.Save(output, new JpegEncoder { Quality = 90 });
var bytes = output.ToArray();
if (bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8)
    return Fail("JPEG encode did not produce a JPEG stream");

var ascii = resized.ToAsciiArt(maxWidth: 4);
if (string.IsNullOrWhiteSpace(ascii))
    return Fail("TextArt render produced no output");

Console.WriteLine($"decoded {image.Width}x{image.Height}, jpeg {bytes.Length} bytes, ascii lines {ascii.Split('\n').Length}");
Console.WriteLine("SMOKE OK");
return 0;

static int Fail(string message)
{
    Console.Error.WriteLine($"SMOKE FAILED: {message}");
    return 1;
}
