using ASCIIWallpaperStudio.Core.Models;
using ASCIIWallpaperStudio.ImageProcessing;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class GaussianImageSharpenerTests
{
    private readonly GaussianImageSharpener _sharpener = new();

    [Fact]
    public void Sharpen_ZeroAmount_ReturnsInputUnchanged()
    {
        var image = SolidColor(10, 10, 100, 120, 140);

        var result = _sharpener.Sharpen(image, 0f);

        Assert.Same(image, result);
    }

    [Fact]
    public void Sharpen_NegativeAmount_ReturnsInputUnchanged()
    {
        var image = SolidColor(10, 10, 100, 120, 140);

        var result = _sharpener.Sharpen(image, -1f);

        Assert.Same(image, result);
    }

    [Fact]
    public void Sharpen_PositiveAmount_PreservesDimensions()
    {
        var image = SolidColor(20, 20, 100, 120, 140);

        var result = _sharpener.Sharpen(image, 2f);

        Assert.Equal(20, result.Width);
        Assert.Equal(20, result.Height);
        Assert.Equal(20 * 20 * 4, result.Rgba.Length);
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
