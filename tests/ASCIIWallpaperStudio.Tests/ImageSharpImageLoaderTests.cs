using ASCIIWallpaperStudio.ImageProcessing;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

/// <summary>Confirms ImageSharpImageLoader's format auto-detection actually decodes the formats M5 adds
/// (BMP/GIF/TIFF/WEBP), not just PNG/JPEG. Fixtures are built in-memory with ImageSharp's own encoders,
/// mirroring PipelineDefaultRegressionTests -- no checked-in binary files.</summary>
public class ImageSharpImageLoaderTests
{
    private readonly ImageSharpImageLoader _loader = new();

    [Fact]
    public async Task LoadAsync_Bmp_DecodesExactPixels()
    {
        var path = await CreateGradientFixtureAsync(fileExtension: ".bmp", (image, path) => image.SaveAsBmpAsync(path));
        try
        {
            var result = await _loader.LoadAsync(path);
            AssertMatchesGradient(result, width: 16, height: 8);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LoadAsync_Tiff_DecodesExactPixels()
    {
        var path = await CreateGradientFixtureAsync(fileExtension: ".tiff", (image, path) => image.SaveAsTiffAsync(path));
        try
        {
            var result = await _loader.LoadAsync(path);
            AssertMatchesGradient(result, width: 16, height: 8);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LoadAsync_Webp_LosslessDecodesExactPixels()
    {
        var path = await CreateGradientFixtureAsync(
            fileExtension: ".webp",
            (image, path) => image.SaveAsWebpAsync(path, new WebpEncoder { FileFormat = WebpFileFormatType.Lossless }));
        try
        {
            var result = await _loader.LoadAsync(path);
            AssertMatchesGradient(result, width: 16, height: 8);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LoadAsync_Gif_DecodesSolidQuadrantsExactly()
    {
        // Solid color blocks, not a gradient -- GIF's default encoder palette-quantizes, which would make a
        // gradient fail exact-equality assertions.
        var path = Path.Combine(Path.GetTempPath(), $"ascii-wallpaper-studio-test-{Guid.NewGuid():N}.gif");
        using (var image = FourQuadrantImage())
        {
            await image.SaveAsGifAsync(path);
        }

        try
        {
            var result = await _loader.LoadAsync(path);

            Assert.Equal(4, result.Width);
            Assert.Equal(4, result.Height);
            AssertPixel(result, x: 0, y: 0, 10, 20, 30); // top-left
            AssertPixel(result, x: 3, y: 0, 110, 120, 130); // top-right
            AssertPixel(result, x: 0, y: 3, 210, 220, 230); // bottom-left
            AssertPixel(result, x: 3, y: 3, 40, 50, 60); // bottom-right
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LoadAsync_MultiFrameGif_UsesOnlyFirstFrame()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ascii-wallpaper-studio-test-{Guid.NewGuid():N}.gif");
        using (var image = new Image<Rgba32>(2, 2))
        {
            var frame0Color = new Rgba32(10, 20, 30, 255);
            var frame1Color = new Rgba32(200, 150, 100, 255);

            image[0, 0] = frame0Color;
            image[1, 0] = frame0Color;
            image[0, 1] = frame0Color;
            image[1, 1] = frame0Color;

            var frame1Pixels = new Rgba32[4];
            Array.Fill(frame1Pixels, frame1Color);
            image.Frames.AddFrame(frame1Pixels);

            Assert.Equal(2, image.Frames.Count); // sanity check the fixture really is multi-frame
            await image.SaveAsGifAsync(path);
        }

        try
        {
            var result = await _loader.LoadAsync(path);

            AssertPixel(result, x: 0, y: 0, 10, 20, 30); // must be frame 0's color, not frame 1's (200,150,100)
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task<string> CreateGradientFixtureAsync(string fileExtension, Func<Image<Rgba32>, string, Task> save)
    {
        var path = Path.Combine(Path.GetTempPath(), $"ascii-wallpaper-studio-test-{Guid.NewGuid():N}{fileExtension}");
        using var image = new Image<Rgba32>(16, 8);
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                var r = (byte)(x * 255 / (image.Width - 1));
                var g = (byte)(y * 255 / (image.Height - 1));
                var b = (byte)((x + y) * 255 / (image.Width + image.Height - 2));
                image[x, y] = new Rgba32(r, g, b, 255);
            }
        }

        await save(image, path);
        return path;
    }

    private static void AssertMatchesGradient(ASCIIWallpaperStudio.Core.Models.DecodedImage result, int width, int height)
    {
        Assert.Equal(width, result.Width);
        Assert.Equal(height, result.Height);

        for (var y = 0; y < height; y += 3)
        {
            for (var x = 0; x < width; x += 3)
            {
                var expectedR = (byte)(x * 255 / (width - 1));
                var expectedG = (byte)(y * 255 / (height - 1));
                var expectedB = (byte)((x + y) * 255 / (width + height - 2));
                AssertPixel(result, x, y, expectedR, expectedG, expectedB);
            }
        }
    }

    private static void AssertPixel(ASCIIWallpaperStudio.Core.Models.DecodedImage result, int x, int y, byte r, byte g, byte b)
    {
        var offset = (y * result.Width + x) * 4;
        Assert.Equal(r, result.Rgba[offset]);
        Assert.Equal(g, result.Rgba[offset + 1]);
        Assert.Equal(b, result.Rgba[offset + 2]);
    }

    private static Image<Rgba32> FourQuadrantImage()
    {
        var image = new Image<Rgba32>(4, 4);
        for (var y = 0; y < 4; y++)
        {
            for (var x = 0; x < 4; x++)
            {
                image[x, y] = (x < 2, y < 2) switch
                {
                    (true, true) => new Rgba32(10, 20, 30, 255),
                    (false, true) => new Rgba32(110, 120, 130, 255),
                    (true, false) => new Rgba32(210, 220, 230, 255),
                    (false, false) => new Rgba32(40, 50, 60, 255),
                };
            }
        }

        return image;
    }
}
