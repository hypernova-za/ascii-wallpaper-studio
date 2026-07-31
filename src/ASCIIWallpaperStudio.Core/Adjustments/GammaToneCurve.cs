using ASCIIWallpaperStudio.Core.Interfaces;

namespace ASCIIWallpaperStudio.Core.Adjustments;

/// <summary>amount: 0.1-3.0, 1.0 is neutral. gamma &gt; 1 brightens midtones (exponent = 1/gamma),
/// matching the common photo-tool convention.</summary>
public sealed class GammaToneCurve : IToneCurve
{
    public byte[] BuildLut(float amount)
    {
        var exponent = 1.0 / Math.Max(amount, 0.01f);
        var lut = new byte[256];
        for (var i = 0; i < 256; i++)
        {
            var value = Math.Pow(i / 255.0, exponent) * 255.0;
            lut[i] = (byte)Math.Clamp(Math.Round(value), 0, 255);
        }

        return lut;
    }
}
