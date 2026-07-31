using ASCIIWallpaperStudio.Core.Models;
using ASCIIWallpaperStudio.ImageProcessing;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class LuminanceGrayscaleConverterTests
{
    private readonly LuminanceGrayscaleConverter _converter = new();

    [Fact]
    public void Convert_SolidBlack_ReturnsZeroLuminance()
    {
        var image = SolidColor(4, 4, 0, 0, 0);

        var result = _converter.Convert(image, targetColumns: 4, targetRows: 4);

        Assert.All(result.Luminance, value => Assert.Equal(0, value));
    }

    [Fact]
    public void Convert_SolidWhite_ReturnsMaxLuminance()
    {
        var image = SolidColor(4, 4, 255, 255, 255);

        var result = _converter.Convert(image, targetColumns: 4, targetRows: 4);

        Assert.All(result.Luminance, value => Assert.Equal(255, value));
    }

    [Fact]
    public void Convert_SolidRed_UsesRec709LumaCoefficients()
    {
        var image = SolidColor(2, 2, 255, 0, 0);

        var result = _converter.Convert(image, targetColumns: 2, targetRows: 2);

        // Rec. 709: 0.2126*255 = 54.213 -> truncates to 54.
        Assert.All(result.Luminance, value => Assert.Equal(54, value));
    }

    [Fact]
    public void Convert_ResizesToRequestedGridDimensions()
    {
        var image = SolidColor(200, 100, 128, 128, 128);

        var result = _converter.Convert(image, targetColumns: 40, targetRows: 15);

        Assert.Equal(40, result.Width);
        Assert.Equal(15, result.Height);
        Assert.Equal(40 * 15, result.Luminance.Length);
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
