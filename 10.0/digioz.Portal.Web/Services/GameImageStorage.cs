using SkiaSharp;

namespace digioz.Portal.Web.Services
{
    public record GameImageSaveResult(string? Url, string? Error)
    {
        public bool Success => Url != null;

        public static GameImageSaveResult Saved(string url) => new(url, null);
        public static GameImageSaveResult Failed(string error) => new(null, error);
    }

    public interface IGameImageStorage
    {
        /// <summary>
        /// Validates an uploaded image and saves an upright copy under wwwroot,
        /// scaled down to fit within <paramref name="maxDimension"/> pixels.
        /// </summary>
        Task<GameImageSaveResult> SaveAsync(IFormFile file, int maxDimension);

        /// <summary>
        /// Deletes a previously saved image. URLs outside the game image folder are ignored.
        /// </summary>
        void Delete(string? imageUrl);
    }

    public class GameImageStorage : IGameImageStorage
    {
        public const string UrlPrefix = "/uploads/games/";
        public const long MaxFileSizeBytes = 5 * 1024 * 1024;
        // Stays below the default 30 MB request limit of Kestrel and IIS.
        public const long MaxUploadBytes = 25 * 1024 * 1024;
        public const int CoverDimension = 900;
        public const int PreviewDimension = 1600;

        // Guards against small files that decode into enormous bitmaps.
        private const int MaxSourceDimension = 8000;
        private const int Quality = 90;

        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<GameImageStorage> _logger;

        public GameImageStorage(IWebHostEnvironment environment, ILogger<GameImageStorage> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        private string ImageFolder => Path.Combine(_environment.WebRootPath, "uploads", "games");

        public async Task<GameImageSaveResult> SaveAsync(IFormFile file, int maxDimension)
        {
            var name = Path.GetFileName(file.FileName);

            if (file.Length == 0)
            {
                return GameImageSaveResult.Failed($"'{name}' is empty.");
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return GameImageSaveResult.Failed($"'{name}' must be 5 MB or smaller.");
            }

            try
            {
                using var buffer = new MemoryStream();
                await file.CopyToAsync(buffer);
                var data = buffer.ToArray();

                using var encoded = SKData.CreateCopy(data);
                using var codec = SKCodec.Create(encoded);

                // The extension comes from the actual content, never from the client's file name.
                var extension = codec?.EncodedFormat switch
                {
                    SKEncodedImageFormat.Jpeg => ".jpg",
                    SKEncodedImageFormat.Png => ".png",
                    SKEncodedImageFormat.Webp => ".webp",
                    _ => null
                };

                if (codec == null || extension == null)
                {
                    return GameImageSaveResult.Failed($"'{name}' must be a JPG, PNG or WebP image.");
                }

                if (codec.Info.Width > MaxSourceDimension || codec.Info.Height > MaxSourceDimension)
                {
                    return GameImageSaveResult.Failed($"'{name}' must be no larger than {MaxSourceDimension} x {MaxSourceDimension} pixels.");
                }

                using var image = Process(data, codec.EncodedOrigin, maxDimension);
                using var output = image?.Encode(codec.EncodedFormat, Quality);
                if (output == null)
                {
                    return GameImageSaveResult.Failed($"'{name}' could not be processed.");
                }

                Directory.CreateDirectory(ImageFolder);
                var fileName = $"{Guid.NewGuid():N}{extension}";
                using (var stream = File.Create(Path.Combine(ImageFolder, fileName)))
                {
                    output.SaveTo(stream);
                }

                return GameImageSaveResult.Saved(UrlPrefix + fileName);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Could not save game image");
                return GameImageSaveResult.Failed($"'{name}' could not be saved.");
            }
        }

        public void Delete(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith(UrlPrefix, StringComparison.Ordinal))
            {
                return;
            }

            var path = Path.Combine(ImageFolder, Path.GetFileName(imageUrl));

            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Could not delete game image {Path}", path);
            }
        }

        private static SKBitmap? Process(byte[] data, SKEncodedOrigin origin, int maxDimension)
        {
            var decoded = SKBitmap.Decode(data);
            if (decoded == null)
            {
                return null;
            }

            var scale = Math.Min(1f, (float)maxDimension / Math.Max(decoded.Width, decoded.Height));
            if (scale < 1f)
            {
                var size = new SKImageInfo(
                    Math.Max(1, (int)Math.Round(decoded.Width * scale)),
                    Math.Max(1, (int)Math.Round(decoded.Height * scale)),
                    decoded.ColorType,
                    decoded.AlphaType);
                var resized = decoded.Resize(size, new SKSamplingOptions(SKCubicResampler.Mitchell));
                decoded.Dispose();
                if (resized == null)
                {
                    return null;
                }
                decoded = resized;
            }

            if (origin == SKEncodedOrigin.TopLeft)
            {
                return decoded;
            }

            using (decoded)
            {
                return Orient(decoded, origin);
            }
        }

        /// <summary>
        /// Applies the EXIF orientation, which is otherwise lost when a camera photo is re-encoded.
        /// </summary>
        private static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
        {
            float w = source.Width, h = source.Height;
            var swapsSides = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
                or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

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

            var result = new SKBitmap(new SKImageInfo(
                swapsSides ? source.Height : source.Width,
                swapsSides ? source.Width : source.Height,
                source.ColorType,
                source.AlphaType));

            using var canvas = new SKCanvas(result);
            canvas.Clear(SKColors.Transparent);
            canvas.SetMatrix(matrix);
            canvas.DrawBitmap(source, 0, 0);
            canvas.Flush();
            return result;
        }
    }
}
