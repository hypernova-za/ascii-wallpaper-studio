using ASCIIWallpaperStudio.Core.Mapping;
using ASCIIWallpaperStudio.Core.Models;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class LuminanceAsciiMapperTests
{
    private readonly LuminanceAsciiMapper _mapper = new();
    private static readonly AsciiCharacterSet Ramp = new("Test", "@%#*+=-:.");

    [Fact]
    public void Map_DarkestLuminance_ReturnsFirstRampCharacter()
    {
        var grayscale = SinglePixel(0);

        var grid = _mapper.Map(grayscale, Ramp);

        Assert.Equal(Ramp.Ramp[0], grid[0, 0]);
    }

    [Fact]
    public void Map_LightestLuminance_ReturnsLastRampCharacter()
    {
        var grayscale = SinglePixel(255);

        var grid = _mapper.Map(grayscale, Ramp);

        Assert.Equal(Ramp.Ramp[^1], grid[0, 0]);
    }

    [Fact]
    public void Map_MidpointLuminance_ReturnsMiddleOfRamp()
    {
        var grayscale = SinglePixel(128);

        var grid = _mapper.Map(grayscale, Ramp);

        // 8 characters after index 0, so 128 * 8 / 255 = 4.01 -> index 4 ('+').
        Assert.Equal(Ramp.Ramp[4], grid[0, 0]);
    }

    [Fact]
    public void Map_PreservesGridDimensions()
    {
        var grayscale = new GrayscaleImage(3, 2, new byte[] { 0, 50, 100, 150, 200, 255 });

        var grid = _mapper.Map(grayscale, Ramp);

        Assert.Equal(3, grid.Columns);
        Assert.Equal(2, grid.Rows);
    }

    [Fact]
    public void Map_EmptyRamp_Throws()
    {
        var grayscale = SinglePixel(128);
        var emptyRamp = new AsciiCharacterSet("Empty", "");

        Assert.Throws<ArgumentException>(() => _mapper.Map(grayscale, emptyRamp));
    }

    private static GrayscaleImage SinglePixel(byte luminance) => new(1, 1, [luminance]);
}
