using NUnit.Framework;
using FluentAssertions;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SkiaSharp;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    [Category("Unit")]
    [Category("Services")]
    [Category("Games")]
    public class GameImageStorageTests
    {
        private string _webRoot;
        private GameImageStorage _storage;

        [SetUp]
        public void Setup()
        {
            _webRoot = Path.Combine(Path.GetTempPath(), "gameimage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_webRoot);

            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(x => x.WebRootPath).Returns(_webRoot);
            _storage = new GameImageStorage(environment.Object, NullLogger<GameImageStorage>.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_webRoot, recursive: true);
        }

        private Task<GameImageSaveResult> Save(byte[] data, string fileName = "image.png")
        {
            var file = new FormFile(new MemoryStream(data), 0, data.Length, "CoverImageFile", fileName);
            return _storage.SaveAsync(file, GameImageStorage.CoverDimension);
        }

        private static byte[] CreatePng(int width, int height)
        {
            using var bitmap = new SKBitmap(width, height);
            bitmap.Erase(SKColors.SteelBlue);
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        // A JPEG with a red left half, carrying an EXIF orientation tag as a camera would write it.
        private static byte[] CreateJpegWithOrientation(int width, int height, byte orientation)
        {
            using var bitmap = new SKBitmap(width, height);
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Blue);
                using var paint = new SKPaint { Color = SKColors.Red };
                canvas.DrawRect(0, 0, width / 2, height, paint);
            }
            using var encoded = bitmap.Encode(SKEncodedImageFormat.Jpeg, 95);
            var jpeg = encoded.ToArray();

            byte[] exif =
            {
                0xFF, 0xE1, 0x00, 0x22,
                (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00,
                (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
                0x00, 0x01,
                0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, orientation, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00
            };
            return jpeg.Take(2).Concat(exif).Concat(jpeg.Skip(2)).ToArray();
        }

        private string ToPath(string url) => Path.Combine(_webRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

        [Test]
        public async Task SaveAsync_UsesExtensionFromContentAndResizes()
        {
            var result = await Save(CreatePng(1800, 900), "cover.exe");

            result.Success.Should().BeTrue();
            result.Url.Should().StartWith(GameImageStorage.UrlPrefix).And.EndWith(".png");
            using var saved = SKBitmap.Decode(ToPath(result.Url!));
            saved.Width.Should().Be(900);
            saved.Height.Should().Be(450);
        }

        // For each orientation: the expected size and where the red half ends up once upright.
        [TestCase(1, 60, 40, 5, 20)]
        [TestCase(2, 60, 40, 55, 20)]
        [TestCase(3, 60, 40, 55, 20)]
        [TestCase(4, 60, 40, 5, 20)]
        [TestCase(5, 40, 60, 20, 5)]
        [TestCase(6, 40, 60, 20, 5)]
        [TestCase(7, 40, 60, 20, 55)]
        [TestCase(8, 40, 60, 20, 55)]
        public async Task SaveAsync_AppliesExifOrientation(byte orientation, int width, int height, int redX, int redY)
        {
            var result = await Save(CreateJpegWithOrientation(60, 40, orientation), "photo.jpg");

            using var saved = SKBitmap.Decode(ToPath(result.Url!));
            saved.Width.Should().Be(width);
            saved.Height.Should().Be(height);
            saved.GetPixel(redX, redY).Red.Should().BeGreaterThan(200);
            saved.GetPixel(width - 1 - redX, height - 1 - redY).Blue.Should().BeGreaterThan(200);
        }

        [Test]
        public async Task SaveAsync_RejectsNonImageContent()
        {
            var result = await Save("<script></script>"u8.ToArray());

            result.Success.Should().BeFalse();
            result.Error.Should().Contain("JPG, PNG or WebP");
            Directory.Exists(Path.Combine(_webRoot, "uploads")).Should().BeFalse();
        }

        [Test]
        public async Task SaveAsync_RejectsOversizedFile()
        {
            var result = await Save(new byte[GameImageStorage.MaxFileSizeBytes + 1]);

            result.Success.Should().BeFalse();
            result.Error.Should().Contain("5 MB");
        }

        [Test]
        public async Task Delete_RemovesSavedImage()
        {
            var result = await Save(CreatePng(10, 10));

            _storage.Delete(result.Url);

            File.Exists(ToPath(result.Url!)).Should().BeFalse();
        }

        [Test]
        public void Delete_IgnoresUrlsOutsideTheImageFolder()
        {
            var other = Path.Combine(_webRoot, "keep.txt");
            File.WriteAllText(other, "keep");

            _storage.Delete("/keep.txt");
            _storage.Delete(GameImageStorage.UrlPrefix + "../../keep.txt");

            File.Exists(other).Should().BeTrue();
        }
    }
}
