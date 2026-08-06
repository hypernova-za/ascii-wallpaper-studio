using ASCIIWallpaperStudio.Core.Coloring;
using ASCIIWallpaperStudio.Core.Models;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class ColorGridSamplerTests
{
    private readonly ColorGridSampler _sampler = new();

    [Fact]
    public void Sample_SolidColor_EveryCellMatchesSource()
    {
        var image = SolidColor(4, 4, 10, 20, 30);

        var grid = _sampler.Sample(image);

        for (var row = 0; row < grid.Rows; row++)
        {
            for (var col = 0; col < grid.Columns; col++)
            {
                Assert.Equal(new RgbaColor(10, 20, 30, 255), grid[row, col]);
            }
        }
    }

    [Fact]
    public void Sample_PreservesImageDimensions()
    {
        var image = SolidColor(40, 15, 128, 128, 128);

        var grid = _sampler.Sample(image);

        Assert.Equal(40, grid.Columns);
        Assert.Equal(15, grid.Rows);
    }

    [Fact]
    public void Sample_ForcesAlphaOpaque_RegardlessOfSourceAlpha()
    {
        var image = SolidColorWithAlpha(2, 2, 10, 20, 30, alpha: 50);

        var grid = _sampler.Sample(image);

        Assert.Equal((byte)255, grid[0, 0].A);
    }

    [Fact]
    public void Sample_ExtractsCorrectQuadrant_NotJustAnAverage()
    {
        // Four 2x2 color quadrants inside a 4x4 image; each cell must pick up its own quadrant's
        // color, proving per-cell positional correctness rather than e.g. a single blended average.
        var image = FourQuadrants();

        var grid = _sampler.Sample(image);

        Assert.Equal(new RgbaColor(10, 20, 30, 255), grid[0, 0]); // top-left
        Assert.Equal(new RgbaColor(110, 120, 130, 255), grid[0, 3]); // top-right
        Assert.Equal(new RgbaColor(210, 220, 230, 255), grid[3, 0]); // bottom-left
        Assert.Equal(new RgbaColor(40, 50, 60, 255), grid[3, 3]); // bottom-right
    }

    private static DecodedImage FourQuadrants()
    {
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

    private static DecodedImage SolidColor(int width, int height, byte r, byte g, byte b) =>
        SolidColorWithAlpha(width, height, r, g, b, alpha: 255);

    private static DecodedImage SolidColorWithAlpha(int width, int height, byte r, byte g, byte b, byte alpha)
    {
        var rgba = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++)
        {
            rgba[i * 4] = r;
            rgba[i * 4 + 1] = g;
            rgba[i * 4 + 2] = b;
            rgba[i * 4 + 3] = alpha;
        }

        return new DecodedImage(width, height, rgba);
    }
}
