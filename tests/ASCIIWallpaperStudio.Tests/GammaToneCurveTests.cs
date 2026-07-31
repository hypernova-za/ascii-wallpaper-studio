using ASCIIWallpaperStudio.Core.Adjustments;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class GammaToneCurveTests
{
    private readonly GammaToneCurve _curve = new();

    [Fact]
    public void BuildLut_NeutralAmount_IsIdentity()
    {
        var lut = _curve.BuildLut(1f);

        for (var i = 0; i < 256; i++)
        {
            Assert.Equal((byte)i, lut[i]);
        }
    }

    [Fact]
    public void BuildLut_PreservesBoundaries()
    {
        var lut = _curve.BuildLut(2.2f);

        Assert.Equal(0, lut[0]);
        Assert.Equal(255, lut[255]);
    }

    [Fact]
    public void BuildLut_GammaAboveOne_BrightensMidtones()
    {
        var lut = _curve.BuildLut(2.2f);

        Assert.Equal(186, lut[128]);
        Assert.True(lut[128] > 128);
    }

    [Fact]
    public void BuildLut_GammaBelowOne_DarkensMidtones()
    {
        var lut = _curve.BuildLut(0.5f);

        Assert.Equal(64, lut[128]);
        Assert.True(lut[128] < 128);
    }
}
