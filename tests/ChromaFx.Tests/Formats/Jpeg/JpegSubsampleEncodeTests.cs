using ChromaFx.Core;
using ChromaFx.Core.Colors;
using ChromaFx.IO;
using ChromaFx.IO.Encoders;
using Xunit;

namespace ChromaFx.Tests.Formats.Jpeg;

public class JpegSubsampleEncodeTests
{
    [Fact]
    public void Encode420_Default_RoundTripsDecodablePixels()
    {
        var source = new Image(64, 48);
        for (var y = 0; y < source.Height; y++)
        {
            var row = source.GetRowSpan(y);
            for (var x = 0; x < source.Width; x++)
                row[x] = new Color((byte)(x * 3), (byte)(y * 4), (byte)(x + y), 255);
        }

        using var stream = new MemoryStream();
        source.Save(stream, new JpegEncoder { Quality = 90 });
        var bytes = stream.ToArray();
        Assert.True(bytes.Length > 100);

        using var decodeStream = new MemoryStream(bytes);
        var decoded = Image.Load(decodeStream);
        Assert.Equal(source.Width, decoded.Width);
        Assert.Equal(source.Height, decoded.Height);

        // Lossy JPEG + 4:2:0 — allow generous per-channel delta, not bit identity.
        long totalDelta = 0;
        for (var y = 0; y < source.Height; y++)
        {
            var a = source.GetRowSpan(y);
            var b = decoded.GetRowSpan(y);
            for (var x = 0; x < source.Width; x++)
            {
                totalDelta += Math.Abs(a[x].R - b[x].R);
                totalDelta += Math.Abs(a[x].G - b[x].G);
                totalDelta += Math.Abs(a[x].B - b[x].B);
            }
        }

        var meanDelta = totalDelta / (double)(source.Width * source.Height * 3);
        Assert.True(meanDelta < 12.0, $"Mean channel delta too high: {meanDelta}");
    }

    [Fact]
    public void Encode444_OptIn_StillDecodable()
    {
        var source = new Image(32, 32);
        source.Fill(new Color(40, 80, 120, 255));
        using var stream = new MemoryStream();
        source.Save(
            stream,
            new JpegEncoder { Quality = 85, Subsample = JpegChromaSubsample.Ratio444 }
        );
        using var decodeStream = new MemoryStream(stream.ToArray());
        var decoded = Image.Load(decodeStream);
        Assert.Equal(32, decoded.Width);
        Assert.Equal(32, decoded.Height);
    }
}
