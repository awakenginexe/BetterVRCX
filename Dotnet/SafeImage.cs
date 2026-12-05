using System;
using System.IO;
using SkiaSharp;

namespace VRCX
{
    /// <summary>
    /// Decoding and pixel helpers for images from users, VRChat and the screenshot folder.
    /// Only PNG, JPEG, GIF, WebP and BMP are accepted: the file signature is checked before
    /// Skia sees the data, and the codec Skia picks must match it, so no other decoder
    /// (ICO, WBMP, HEIF, AVIF, RAW...) can be reached with a crafted file.
    /// Dimensions are capped before any pixel memory is allocated.
    /// </summary>
    internal static class SafeImage
    {
        // 16K per side covers 8K VRChat screenshots; 100 MP keeps one decode under ~400 MB.
        internal const int MaxDimension = 16384;
        internal const long MaxPixels = 100_000_000;

        internal static SKBitmap Decode(string path) => Decode(File.ReadAllBytes(path));

        internal static SKBitmap Decode(byte[] data)
        {
            var format = DetectFormat(data) ?? throw new InvalidDataException("Unsupported image format.");
            using var skData = SKData.CreateCopy(data);
            using var codec = SKCodec.Create(skData) ?? throw new InvalidDataException("Invalid image data.");
            if (codec.EncodedFormat != format)
                throw new InvalidDataException("Image data does not match its format.");

            var info = codec.Info;
            if (info.Width <= 0 || info.Height <= 0 || info.Width > MaxDimension || info.Height > MaxDimension ||
                (long)info.Width * info.Height > MaxPixels)
                throw new InvalidDataException($"Image dimensions {info.Width}x{info.Height} are not allowed.");

            var target = new SKImageInfo(info.Width, info.Height, SKImageInfo.PlatformColorType,
                info.AlphaType == SKAlphaType.Opaque ? SKAlphaType.Opaque : SKAlphaType.Premul, info.ColorSpace);
            var bitmap = new SKBitmap();
            try
            {
                if (!bitmap.TryAllocPixels(target))
                    throw new InvalidDataException("Not enough memory to decode image.");
                var result = codec.GetPixels(target, bitmap.GetPixels());
                // IncompleteInput keeps the decoded part, like browsers do with truncated files.
                if (result != SKCodecResult.Success && result != SKCodecResult.IncompleteInput)
                    throw new InvalidDataException($"Failed to decode image: {result}.");
                return Orient(bitmap, codec.EncodedOrigin);
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        internal static SKEncodedImageFormat? DetectFormat(ReadOnlySpan<byte> data)
        {
            if (data.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
                return SKEncodedImageFormat.Png;
            if (data.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
                return SKEncodedImageFormat.Jpeg;
            if (data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8))
                return SKEncodedImageFormat.Gif;
            if (data.Length >= 12 && data.StartsWith("RIFF"u8) && data.Slice(8, 4).SequenceEqual("WEBP"u8))
                return SKEncodedImageFormat.Webp;
            if (data.StartsWith("BM"u8))
                return SKEncodedImageFormat.Bmp;
            return null;
        }

        /// <summary>Returns a new bitmap; the source is left untouched.</summary>
        internal static SKBitmap Resize(SKBitmap source, int width, int height)
        {
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            // Big reductions sample from mipmaps so detail averages instead of aliasing;
            // everything else uses Catmull-Rom bicubic.
            var sampling = width * 2 <= source.Width || height * 2 <= source.Height
                ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)
                : new SKSamplingOptions(SKCubicResampler.CatmullRom);
            return source.Resize(source.Info.WithSize(width, height), sampling)
                   ?? throw new InvalidOperationException($"Failed to resize image to {width}x{height}.");
        }

        /// <summary>A blank bitmap in the same pixel format and color space as <paramref name="like"/>.</summary>
        internal static SKBitmap Create(int width, int height, SKBitmap like, bool opaque)
        {
            return new SKBitmap(new SKImageInfo(width, height, like.ColorType,
                opaque ? SKAlphaType.Opaque : SKAlphaType.Premul, like.ColorSpace));
        }

        /// <summary>Rotates 270 degrees clockwise (90 counter-clockwise). Takes ownership of <paramref name="source"/>.</summary>
        internal static SKBitmap Rotate270(SKBitmap source) => Orient(source, SKEncodedOrigin.LeftBottom);

        internal static byte[] EncodePng(SKBitmap bitmap)
        {
            using var stream = new MemoryStream();
            if (!bitmap.Encode(stream, SKEncodedImageFormat.Png, 100))
                throw new InvalidOperationException("Failed to encode PNG.");
            return stream.ToArray();
        }

        internal static byte[] EncodeJpeg(SKBitmap bitmap, int quality)
        {
            using var stream = new MemoryStream();
            if (!bitmap.Encode(stream, SKEncodedImageFormat.Jpeg, quality))
                throw new InvalidOperationException("Failed to encode JPEG.");
            return stream.ToArray();
        }

        /// <summary>Applies an EXIF orientation. Takes ownership of <paramref name="bitmap"/>.</summary>
        private static SKBitmap Orient(SKBitmap bitmap, SKEncodedOrigin origin)
        {
            if (origin == SKEncodedOrigin.TopLeft)
                return bitmap;

            float w = bitmap.Width, h = bitmap.Height;
            // x' = ScaleX*x + SkewX*y + TransX, y' = SkewY*x + ScaleY*y + TransY
            var matrix = origin switch
            {
                SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
                SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
                SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
                _ => SKMatrix.Identity
            };
            var swap = origin >= SKEncodedOrigin.LeftTop;
            var rotated = new SKBitmap(bitmap.Info.WithSize(swap ? bitmap.Height : bitmap.Width,
                swap ? bitmap.Width : bitmap.Height));
            using (var canvas = new SKCanvas(rotated))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.SetMatrix(matrix);
                canvas.DrawBitmap(bitmap, 0, 0);
            }
            bitmap.Dispose();
            return rotated;
        }
    }
}
