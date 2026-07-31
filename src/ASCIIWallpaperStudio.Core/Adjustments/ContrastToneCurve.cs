using ASCIIWallpaperStudio.Core.Interfaces;

namespace ASCIIWallpaperStudio.Core.Adjustments;

/// <summary>amount: 0.0-2.0, 1.0 is neutral. Pivots around the midpoint (128).</summary>
public sealed class ContrastToneCurve : IToneCurve
{
    public byte[] BuildLut(float amount)
    {
        var lut = new byte[256];
        for (var i = 0; i < 256; i++)
        {
            var value = (i - 128) * amount + 128;
            lut[i] = (byte)Math.Clamp(Math.Round(value), 0, 255);
        }

        return lut;
    }
}
