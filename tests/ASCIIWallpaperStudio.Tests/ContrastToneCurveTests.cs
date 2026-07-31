using ASCIIWallpaperStudio.Core.Adjustments;
using Xunit;

namespace ASCIIWallpaperStudio.Tests;

public class ContrastToneCurveTests
{
    private readonly ContrastToneCurve _curve = new();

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
    public void BuildLut_ClampsAtBoundaries()
    {
        var lut = _curve.BuildLut(2f);

        Assert.Equal(0, lut[0]);
        Assert.Equal(255, lut[255]);
    }

    [Fact]
    public void BuildLut_DoublesDeviationFromMidpoint()
    {
        var lut = _curve.BuildLut(2f);

        // (200-128)*2+128 = 272 -> clamped to 255.
        Assert.Equal(255, lut[200]);
        // (150-128)*2+128 = 172.
        Assert.Equal(172, lut[150]);
    }
}
