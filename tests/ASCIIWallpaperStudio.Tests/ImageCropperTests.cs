using ASCIIWallpaperStudio.Core.Models;
using ASCIIWallpaperStudio.ImageProcessing;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class ImageCropperTests
{
    private readonly ImageSharpImageCropper _cropper = new();

    [Fact]
    public void Crop_ProducesRequestedDimensions()
    {
        var image = SolidColor(200, 100, 128, 128, 128);

        var result = _cropper.Crop(image, new CropRect(10, 10, 40, 15));

        Assert.Equal(40, result.Width);
        Assert.Equal(15, result.Height);
        Assert.Equal(40 * 15 * 4, result.Rgba.Length);
    }

    [Fact]
    public void Crop_SolidColor_StaysSolidColor()
    {
        var image = SolidColor(200, 100, 10, 20, 30);

        var result = _cropper.Crop(image, new CropRect(5, 5, 8, 4));

        for (var i = 0; i < result.Rgba.Length; i += 4)
        {
            Assert.Equal(10, result.Rgba[i]);
            Assert.Equal(20, result.Rgba[i + 1]);
            Assert.Equal(30, result.Rgba[i + 2]);
        }
    }

    [Fact]
    public void Crop_ExtractsCorrectQuadrant_NotJustResizes()
    {
        // Four 2x2 color quadrants inside a 4x4 image; crop the bottom-right quadrant and verify
        // it's the offset (10,20,30) block, not the top-left one, proving X/Y offsets are honored.
        var image = FourQuadrants();

        var result = _cropper.Crop(image, new CropRect(2, 2, 2, 2));

        Assert.Equal(2, result.Width);
        Assert.Equal(2, result.Height);
        for (var i = 0; i < result.Rgba.Length; i += 4)
        {
            Assert.Equal(40, result.Rgba[i]);
            Assert.Equal(50, result.Rgba[i + 1]);
            Assert.Equal(60, result.Rgba[i + 2]);
        }
    }

    private static DecodedImage FourQuadrants()
    {
        // top-left = (10,20,30), top-right = (110,120,130), bottom-left = (210,220,230), bottom-right = (40,50,60)
        var rgba = new byte[4 * 4 * 4];
        for (var y = 0; y < 4; y++)
        {
            for (var x = 0; x < 4; x++)
            {
                var index = (y * 4 + x) * 4;
                var (r, g, b) = (x < 2, y < 2) switch
                {
                    (true, true) => ((byte)10, (byte)20, (byte)30),
                    (false, true) => ((byte)110, (byte)120, (byte)130),
                    (true, false) => ((byte)210, (byte)220, (byte)230),
                    (false, false) => ((byte)40, (byte)50, (byte)60),
                };
                rgba[index] = r;
                rgba[index + 1] = g;
                rgba[index + 2] = b;
                rgba[index + 3] = 255;
            }
        }

        return new DecodedImage(4, 4, rgba);
    }

    private static DecodedImage SolidColor(int width, int height, byte r, byte g, byte b)
    {
        var rgba = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++)
        {
            rgba[i * 4] = r;
            rgba[i * 4 + 1] = g;
            rgba[i * 4 + 2] = b;
            rgba[i * 4 + 3] = 255;
        }

        return new DecodedImage(width, height, rgba);
    }
}
