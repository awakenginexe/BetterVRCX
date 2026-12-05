using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using librsync.net;
using SkiaSharp;

namespace VRCX
{
    public partial class AppApi
    {
        public void PopulateImageHosts(string json)
        {
            var hosts = JsonSerializer.Deserialize<List<string>>(json);
            ImageCache.PopulateImageHosts(hosts);
        }

        public async Task<string> GetImage(string url, string fileId, string version)
        {
            return await ImageCache.GetImage(url, fileId, version);
        }

        public string ResizeImageToFitLimits(string base64data)
        {
            return Convert.ToBase64String(ResizeImageToFitLimits(Convert.FromBase64String(base64data), false));
        }

        public byte[] ResizeImageToFitLimits(byte[] imageData, bool matchingDimensions, int maxWidth = 2000,
            int maxHeight = 2000, long maxSize = 10_000_000)
        {
            var image = SafeImage.Decode(imageData);
            try
            {
                if (image.Width > maxWidth)
                {
                    var sizingFactor = image.Width / (double)maxWidth;
                    var newHeight = (int)Math.Round(image.Height / sizingFactor);
                    Replace(ref image, SafeImage.Resize(image, maxWidth, newHeight));
                }
                if (image.Height > maxHeight)
                {
                    var sizingFactor = image.Height / (double)maxHeight;
                    var newWidth = (int)Math.Round(image.Width / sizingFactor);
                    Replace(ref image, SafeImage.Resize(image, newWidth, maxHeight));
                }
                if (matchingDimensions && image.Width != image.Height)
                {
                    var targetSize = Math.Max(image.Width, image.Height);
                    var squareCanvas = SafeImage.Create(targetSize, targetSize, image, false);
                    var xOffset = (targetSize - image.Width) / 2;
                    var yOffset = (targetSize - image.Height) / 2;
                    using (var canvas = new SKCanvas(squareCanvas))
                    {
                        canvas.Clear(SKColors.Transparent);
                        canvas.DrawBitmap(image, xOffset, yOffset);
                    }
                    Replace(ref image, squareCanvas);
                }

                imageData = SafeImage.EncodePng(image);
                var width = image.Width;
                var height = image.Height;
                for (var i = 0; i < 250 && imageData.Length > maxSize; i++)
                {
                    if (width > height)
                    {
                        var newWidth = width - 25;
                        height = (int)Math.Round(height / (width / (double)newWidth));
                        width = newWidth;
                    }
                    else
                    {
                        var newHeight = height - 25;
                        width = (int)Math.Round(width / (height / (double)newHeight));
                        height = newHeight;
                    }

                    // resample from the full-size image each step so quality does not degrade per step
                    using var smaller = SafeImage.Resize(image, width, height);
                    imageData = SafeImage.EncodePng(smaller);
                }

                if (imageData.Length > maxSize)
                {
                    throw new Exception("Failed to get image into target filesize.");
                }

                return imageData;
            }
            finally
            {
                image.Dispose();
            }
        }

        private static void Replace(ref SKBitmap current, SKBitmap next)
        {
            current.Dispose();
            current = next;
        }

        public byte[] ResizePrintImage(byte[] imageData)
        {
            const int desiredWidth = 1920;
            const int desiredHeight = 1080;

            var image = SafeImage.Decode(imageData);
            try
            {
                if (image.Height > image.Width)
                    image = SafeImage.Rotate270(image);

                // increase size to 1920x1080
                if (image.Width < desiredWidth || image.Height < desiredHeight)
                {
                    const double expectedAspectRatio = 1920.0 / 1080.0;
                    var target = SafeImage.Create(1920, 1080, image, true);
                    var aspectRatio = (double)image.Width / image.Height;
                    int width, height, xOffset, yOffset;

                    if (aspectRatio > expectedAspectRatio)
                    {
                        // Image is wider than 16:9 - scale based on width
                        width = 1920;
                        height = (int)(width / aspectRatio);
                        xOffset = 0;
                        yOffset = (1080 - height) / 2;
                    }
                    else
                    {
                        // Image is taller than 16:9 - scale based on height
                        height = 1080;
                        width = (int)(height * aspectRatio);
                        xOffset = (1920 - width) / 2;
                        yOffset = 0;
                    }
                    using var scaledImage = SafeImage.Resize(image, width, height);
                    using (var canvas = new SKCanvas(target))
                    {
                        canvas.Clear(SKColors.White);
                        canvas.DrawBitmap(scaledImage, xOffset, yOffset);
                    }
                    Replace(ref image, target);
                }

                // limit size to 1920x1080
                if (image.Width > desiredWidth)
                {
                    var sizingFactor = image.Width / (double)desiredWidth;
                    var newHeight = (int)Math.Round(image.Height / sizingFactor);
                    Replace(ref image, SafeImage.Resize(image, desiredWidth, newHeight));
                }
                if (image.Height > desiredHeight)
                {
                    var sizingFactor = image.Height / (double)desiredHeight;
                    var newWidth = (int)Math.Round(image.Width / sizingFactor);
                    Replace(ref image, SafeImage.Resize(image, newWidth, desiredHeight));
                }

                // add white border
                // wtf are these magic numbers
                const int xBorderOffset = 64; // 2048 / 32
                const int yBorderOffset = 69; // 1440 / 20.869
                using var newImage = SafeImage.Create(2048, 1440, image, true);
                // graphics.DrawImage(image, new Rectangle(xOffset, yOffset, image.Width, image.Height));
                var newX = (2048 - image.Width) / 2;
                using (var canvas = new SKCanvas(newImage))
                {
                    canvas.Clear(SKColors.White);
                    canvas.DrawBitmap(image, newX, yBorderOffset);
                }
                return SafeImage.EncodePng(newImage);
            }
            finally
            {
                image.Dispose();
            }
        }

        public async Task CropAllPrints(string ugcFolderPath)
        {
            var folder = Path.Join(GetUGCPhotoLocation(ugcFolderPath), "Prints");

            if (!Directory.Exists(folder))
            {
                return;
            }
            var files = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                await CropPrintImage(file);
            }
        }

        public async Task<bool> CropPrintImage(string path)
        {
            var tempPath = path + ".temp";
            var bytes = await File.ReadAllBytesAsync(path);
            var print = SafeImage.Decode(bytes);
            try
            {
                // validation step to ensure image is actually a print
                if (!CropPrint(ref print))
                    return false;

                await File.WriteAllBytesAsync(tempPath, SafeImage.EncodePng(print));
            }
            finally
            {
                print.Dispose();
            }

            var oldPngFile = new PNGFile(path, false);
            var newPngFile = new PNGFile(tempPath, true);

            // Copy all iTXt chunks to new file
            var textChunks = oldPngFile.GetChunksOfType(PNGChunkTypeFilter.iTXt);

            for (var i = 0; i < textChunks.Count; i++)
            {
                newPngFile.WriteChunk(textChunks[i]);
            }

            oldPngFile.Dispose();
            newPngFile.Dispose();

            // check if file is in use and we have permission to write
            for (var i = 0; i < 10; i++)
            {
                try
                {
                    await using (File.Open(path, FileMode.Append, FileAccess.Write, FileShare.None))
                    {
                        break;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    await Task.Delay(1000);
                }
            }
            try
            {
                File.Move(tempPath, path, true);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Failed to replace cropped print image");
                return false;
            }

            return true;
        }

        public bool CropPrint(ref SKBitmap image)
        {
            if (image.Width != 2048 || image.Height != 1440)
                return false;

            var rectangle = SKRectI.Create(64, 69, 1920, 1080);
            using var subset = new SKBitmap();
            if (!image.ExtractSubset(subset, rectangle))
                return false;
            var cropped = subset.Copy() ?? throw new InvalidOperationException("Failed to crop print.");
            Replace(ref image, cropped);
            return true;
        }

        public async Task<string> SavePrintToFile(string url, string ugcFolderPath, string monthFolder, string fileName)
        {
            var folder = Path.Join(GetUGCPhotoLocation(ugcFolderPath), "Prints", MakeValidFileName(monthFolder));
            Directory.CreateDirectory(folder);
            var filePath = Path.Join(folder, MakeValidFileName(fileName));
            if (File.Exists(filePath))
                return null;

            try
            {
                await ImageCache.SaveImageToFile(url, filePath);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Failed to save print to file");
                return null;
            }

            return filePath;
        }

        public async Task<string> SaveStickerToFile(string url, string ugcFolderPath, string monthFolder, string fileName)
        {
            var folder = Path.Join(GetUGCPhotoLocation(ugcFolderPath), "Stickers", MakeValidFileName(monthFolder));
            Directory.CreateDirectory(folder);
            var filePath = Path.Join(folder, MakeValidFileName(fileName));
            if (File.Exists(filePath))
                return null;

            try
            {
                await ImageCache.SaveImageToFile(url, filePath);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Failed to save print to file");
                return null;
            }

            return filePath;
        }

        public async Task<string> SaveEmojiToFile(string url, string ugcFolderPath, string monthFolder, string fileName)
        {
            var folder = Path.Join(GetUGCPhotoLocation(ugcFolderPath), "Emoji", MakeValidFileName(monthFolder));
            Directory.CreateDirectory(folder);
            var filePath = Path.Join(folder, MakeValidFileName(fileName));
            if (File.Exists(filePath))
                return null;

            try
            {
                await ImageCache.SaveImageToFile(url, filePath);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Failed to save print to file");
                return null;
            }

            return filePath;
        }

        public string MD5File(string blob)
        {
            var fileData = Convert.FromBase64CharArray(blob.ToCharArray(), 0, blob.Length);
            using var md5 = MD5.Create();
            var md5Hash = md5.ComputeHash(fileData);
            return Convert.ToBase64String(md5Hash);
        }

        public string SignFile(string blob)
        {
            var fileData = Convert.FromBase64String(blob);
            using var sig = Librsync.ComputeSignature(new MemoryStream(fileData));
            using var memoryStream = new MemoryStream();
            sig.CopyTo(memoryStream);
            var sigBytes = memoryStream.ToArray();
            return Convert.ToBase64String(sigBytes);
        }

        public string FileLength(string blob)
        {
            var fileData = Convert.FromBase64String(blob);
            return fileData.Length.ToString();
        }
    }
}
