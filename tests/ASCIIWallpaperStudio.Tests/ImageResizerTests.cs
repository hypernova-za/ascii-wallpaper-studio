using ASCIIWallpaperStudio.Core.Models;
using ASCIIWallpaperStudio.ImageProcessing;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class ImageResizerTests
{
    private readonly ImageSharpImageResizer _resizer = new();

    [Fact]
    public void Resize_ProducesRequestedDimensions()
    {
        var image = SolidColor(200, 100, 128, 128, 128);

        var result = _resizer.Resize(image, targetWidth: 40, targetHeight: 15);

        Assert.Equal(40, result.Width);
        Assert.Equal(15, result.Height);
        Assert.Equal(40 * 15 * 4, result.Rgba.Length);
    }

    [Fact]
    public void Resize_SolidColor_StaysSolidColor()
    {
        var image = SolidColor(200, 100, 10, 20, 30);

        var result = _resizer.Resize(image, targetWidth: 8, targetHeight: 4);

        for (var i = 0; i < result.Rgba.Length; i += 4)
        {
            Assert.Equal(10, result.Rgba[i]);
            Assert.Equal(20, result.Rgba[i + 1]);
            Assert.Equal(30, result.Rgba[i + 2]);
        }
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
