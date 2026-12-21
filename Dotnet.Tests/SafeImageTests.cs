using System;
using System.IO;
using System.Linq;
using SkiaSharp;
using VRCX;
using Xunit;

namespace BetterVRCX.Tests;

public class SafeImageTests
{
    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format, int quality = 100)
    {
        using var stream = new MemoryStream();
        Assert.True(bitmap.Encode(stream, format, quality));
        return stream.ToArray();
    }

    /// <summary>Opaque image, left half red, right half blue.</summary>
    private static SKBitmap TwoTone(int width, int height)
    {
        var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Blue);
        using var paint = new SKPaint { Color = SKColors.Red };
        canvas.DrawRect(0, 0, width / 2f, height, paint);
        return bitmap;
    }

    private static byte[] Png(int width, int height)
    {
        using var bitmap = TwoTone(width, height);
        return Encode(bitmap, SKEncodedImageFormat.Png);
    }

    private static SKBitmap DecodeOutput(byte[] data) =>
        SKBitmap.Decode(data) ?? throw new InvalidDataException("output is not an image");

    private static void AssertNear(SKColor expected, SKColor actual)
    {
        Assert.True(Math.Abs(expected.Red - actual.Red) < 40 && Math.Abs(expected.Green - actual.Green) < 40 &&
                    Math.Abs(expected.Blue - actual.Blue) < 40 && Math.Abs(expected.Alpha - actual.Alpha) < 40,
            $"expected {expected}, got {actual}");
    }

    [Theory]
    [InlineData(new byte[] { 0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00, 0, 0, 0, 0 })] // TIFF
    [InlineData(new byte[] { 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x10, 0x10, 0, 0, 0, 0 })] // ICO
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x1C, 0x66, 0x74, 0x79, 0x70, 0x61, 0x76, 0x69, 0x66 })] // AVIF
    [InlineData(new byte[] { 0x71, 0x6F, 0x69, 0x66, 0, 0, 0, 1, 0, 0, 0, 1 })] // QOI
    public void RejectsFormatsOutsideTheAllowList(byte[] header)
    {
        Assert.Null(SafeImage.DetectFormat(header));
        Assert.Throws<InvalidDataException>(() => SafeImage.Decode(header));
    }

    [Fact]
    public void RejectsCorruptDataBehindAnAllowedSignature()
    {
        var data = new byte[64];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(data, 0);
        Assert.Throws<InvalidDataException>(() => SafeImage.Decode(data));
    }

    [Fact]
    public void RejectsHugeDimensionsBeforeAllocatingPixels()
    {
        // valid PNG header claiming 20000x20000, with a tiny IDAT
        var ihdr = new byte[13];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0), 20000);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), 20000);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 6; // RGBA
        var data = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
            .Concat(new PNGChunk { ChunkType = "IHDR", Data = ihdr }.GetBytes())
            .Concat(new PNGChunk { ChunkType = "IDAT", Data = new byte[] { 0x78, 0x9C, 0x03, 0x00, 0x00, 0x00, 0x00, 0x01 } }.GetBytes())
            .Concat(new PNGChunk { ChunkType = "IEND", Data = Array.Empty<byte>() }.GetBytes())
            .ToArray();
        var error = Assert.Throws<InvalidDataException>(() => SafeImage.Decode(data));
        Assert.Contains("20000x20000", error.Message);
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public void DecodesAllowedFormats(SKEncodedImageFormat format)
    {
        using var source = TwoTone(40, 20);
        using var decoded = SafeImage.Decode(Encode(source, format));
        Assert.Equal((40, 20), (decoded.Width, decoded.Height));
        AssertNear(SKColors.Red, decoded.GetPixel(5, 10));
        AssertNear(SKColors.Blue, decoded.GetPixel(35, 10));
    }

    [Fact]
    public void AppliesExifOrientation()
    {
        using var source = TwoTone(40, 20);
        var jpeg = Encode(source, SKEncodedImageFormat.Jpeg);
        // APP1 Exif segment with Orientation = 6 (rotate 90 degrees clockwise), inserted after SOI
        byte[] exif =
        {
            0xFF, 0xE1, 0x00, 0x22, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01, 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, 0x06, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00
        };
        var rotated = jpeg.Take(2).Concat(exif).Concat(jpeg.Skip(2)).ToArray();

        using var decoded = SafeImage.Decode(rotated);
        Assert.Equal((20, 40), (decoded.Width, decoded.Height));
        AssertNear(SKColors.Red, decoded.GetPixel(10, 5));
        AssertNear(SKColors.Blue, decoded.GetPixel(10, 35));
    }

    [Fact]
    public async System.Threading.Tasks.Task MediaReadersRejectMismatchesAndOversizedUploads()
    {
        var api = new AppApiElectron();
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "photo.PNG");
            File.WriteAllText(path, "not a screenshot");
            Assert.Null(api.GetScreenshotBase64(path));
            Assert.Null(api.GetImageBase64(path));
            Assert.Null(await api.GetScreenshotThumbnail(path));
            var png = Png(32, 16);
            File.WriteAllBytes(path, png);
            Assert.Equal(Convert.ToBase64String(png), api.GetScreenshotBase64(path));
            Assert.StartsWith("data:image/png;base64,", api.GetImageBase64(path));
            Assert.StartsWith("data:image/jpeg;base64,", await api.GetScreenshotThumbnail(path));
            var audio = Path.ChangeExtension(path, ".wav");
            File.WriteAllBytes(audio, png);
            Assert.Null(api.GetAudioBase64(audio));
            using (var stream = File.OpenWrite(path))
                stream.SetLength(10_000_001);
            Assert.Null(api.GetScreenshotBase64(path));
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void FitsUploadsIntoLimitsAndKeepsAspectRatio()
    {
        var api = new AppApiElectron();
        using var output = DecodeOutput(api.ResizeImageToFitLimits(Png(3000, 1000), false));
        Assert.Equal((2000, 667), (output.Width, output.Height));
        AssertNear(SKColors.Red, output.GetPixel(100, 333));
        AssertNear(SKColors.Blue, output.GetPixel(1900, 333));
    }

    [Fact]
    public void PadsToSquareWithTransparency()
    {
        var api = new AppApiElectron();
        var result = api.ResizeImageToFitLimits(Png(40, 20), true);
        Assert.Equal(SKEncodedImageFormat.Png, SafeImage.DetectFormat(result));
        using var output = DecodeOutput(result);
        Assert.Equal((40, 40), (output.Width, output.Height));
        Assert.Equal(0, output.GetPixel(0, 0).Alpha);
        Assert.Equal(0, output.GetPixel(39, 39).Alpha);
        AssertNear(SKColors.Red, output.GetPixel(5, 20));
        AssertNear(SKColors.Blue, output.GetPixel(35, 20));
    }

    [Fact]
    public void ShrinksUntilUnderTheByteLimit()
    {
        var api = new AppApiElectron();
        var noisy = new SKBitmap(600, 400, SKColorType.Rgba8888, SKAlphaType.Opaque);
        var random = new Random(1);
        for (var y = 0; y < noisy.Height; y++)
        for (var x = 0; x < noisy.Width; x++)
            noisy.SetPixel(x, y, new SKColor((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256)));
        var input = Encode(noisy, SKEncodedImageFormat.Png);
        noisy.Dispose();
        const long limit = 300_000;
        Assert.True(input.Length > limit);

        var result = api.ResizeImageToFitLimits(input, false, maxSize: limit);
        Assert.True(result.Length <= limit);
        using var output = DecodeOutput(result);
        Assert.True(output.Width < 600);
        Assert.Equal(600 / 400.0, output.Width / (double)output.Height, 1);
    }

    [Fact]
    public void BuildsPrintsFromPortraitImages()
    {
        var api = new AppApiElectron();
        using var output = DecodeOutput(api.ResizePrintImage(Png(100, 200)));
        Assert.Equal((2048, 1440), (output.Width, output.Height));
        AssertNear(SKColors.White, output.GetPixel(5, 5));
        // rotated 90 degrees counter-clockwise: the left (red) half ends up at the bottom
        AssertNear(SKColors.Blue, output.GetPixel(1024, 69 + 200));
        AssertNear(SKColors.Red, output.GetPixel(1024, 69 + 1080 - 200));
    }

    [Fact]
    public void CropsOnlyPrintSizedImages()
    {
        var api = new AppApiElectron();
        var print = TwoTone(2048, 1440);
        Assert.True(api.CropPrint(ref print));
        Assert.Equal((1920, 1080), (print.Width, print.Height));
        print.Dispose();

        var other = TwoTone(100, 100);
        Assert.False(api.CropPrint(ref other));
        Assert.Equal((100, 100), (other.Width, other.Height));
        other.Dispose();
    }
}
