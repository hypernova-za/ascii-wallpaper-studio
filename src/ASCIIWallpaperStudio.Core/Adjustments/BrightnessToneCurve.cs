using ASCIIWallpaperStudio.Core.Interfaces;

namespace ASCIIWallpaperStudio.Core.Adjustments;

/// <summary>amount: -255 to 255, 0 is neutral. Simple additive offset.</summary>
public sealed class BrightnessToneCurve : IToneCurve
{
    public byte[] BuildLut(float amount)
    {
        var lut = new byte[256];
        for (var i = 0; i < 256; i++)
        {
            lut[i] = (byte)Math.Clamp(Math.Round(i + amount), 0, 255);
        }

        return lut;
    }
}
