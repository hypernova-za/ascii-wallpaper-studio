using ASCIIWallpaperStudio.Core.Adjustments;
using ASCIIWallpaperStudio.Core.Models;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class TonalAdjustmentProcessorTests
{
    private readonly TonalAdjustmentProcessor _processor = new(
        new ContrastToneCurve(),
        new BrightnessToneCurve(),
        new GammaToneCurve());

    [Fact]
    public void Apply_NeutralValues_ReturnsSameInstance()
    {
        var image = SolidColor(4, 4, 100, 120, 140, 200);

        var result = _processor.Apply(image, contrast: 1f, brightness: 0f, gamma: 1f);

        Assert.Same(image, result);
    }

    [Fact]
    public void Apply_ContrastOnly_MatchesFormula()
    {
        var image = SolidColor(2, 2, 200, 200, 200, 255);

        var result = _processor.Apply(image, contrast: 2f, brightness: 0f, gamma: 1f);

        // (200-128)*2+128 = 272 -> clamped to 255.
        for (var i = 0; i < result.Rgba.Length; i += 4)
        {
            Assert.Equal(255, result.Rgba[i]);
            Assert.Equal(255, result.Rgba[i + 1]);
            Assert.Equal(255, result.Rgba[i + 2]);
        }
    }

    [Fact]
    public void Apply_PreservesAlphaChannel()
    {
        var image = SolidColor(2, 2, 100, 100, 100, 77);

        var result = _processor.Apply(image, contrast: 1.5f, brightness: 10f, gamma: 1f);

        for (var i = 3; i < result.Rgba.Length; i += 4)
        {
            Assert.Equal(77, result.Rgba[i]);
        }
    }

    private static DecodedImage SolidColor(int width, int height, byte r, byte g, byte b, byte a)
    {
        var rgba = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++)
        {
            rgba[i * 4] = r;
            rgba[i * 4 + 1] = g;
            rgba[i * 4 + 2] = b;
            rgba[i * 4 + 3] = a;
        }

        return new DecodedImage(width, height, rgba);
    }
}
