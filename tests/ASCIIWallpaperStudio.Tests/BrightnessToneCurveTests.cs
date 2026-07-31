using ASCIIWallpaperStudio.Core.Adjustments;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class BrightnessToneCurveTests
{
    private readonly BrightnessToneCurve _curve = new();

    [Fact]
    public void BuildLut_NeutralAmount_IsIdentity()
    {
        var lut = _curve.BuildLut(0f);

        for (var i = 0; i < 256; i++)
        {
            Assert.Equal((byte)i, lut[i]);
        }
    }

    [Fact]
    public void BuildLut_ClampsAtBoundaries()
    {
        var lut = _curve.BuildLut(100f);

        Assert.Equal(255, lut[200]);
        Assert.Equal(255, lut[255]);
    }

    [Fact]
    public void BuildLut_AddsOffset()
    {
        var lut = _curve.BuildLut(50f);

        Assert.Equal(150, lut[100]);

        var darkLut = _curve.BuildLut(-50f);
        Assert.Equal(50, darkLut[100]);
        Assert.Equal(0, darkLut[10]);
    }
}
