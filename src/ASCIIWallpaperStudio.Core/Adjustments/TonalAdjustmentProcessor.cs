using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Adjustments;

public sealed class TonalAdjustmentProcessor : ITonalAdjustmentProcessor
{
    private readonly ContrastToneCurve _contrast;
    private readonly BrightnessToneCurve _brightness;
    private readonly GammaToneCurve _gamma;

    public TonalAdjustmentProcessor(ContrastToneCurve contrast, BrightnessToneCurve brightness, GammaToneCurve gamma)
    {
        _contrast = contrast;
        _brightness = brightness;
        _gamma = gamma;
    }

    public DecodedImage Apply(DecodedImage image, float contrast, float brightness, float gamma)
    {
        if (contrast == 1f && brightness == 0f && gamma == 1f)
        {
            return image;
        }

        var contrastLut = _contrast.BuildLut(contrast);
        var brightnessLut = _brightness.BuildLut(brightness);
        var gammaLut = _gamma.BuildLut(gamma);

        var combined = new byte[256];
        for (var i = 0; i < 256; i++)
        {
            combined[i] = gammaLut[brightnessLut[contrastLut[i]]];
        }

        var rgba = new byte[image.Rgba.Length];
        for (var i = 0; i < image.Rgba.Length; i += 4)
        {
            rgba[i] = combined[image.Rgba[i]];
            rgba[i + 1] = combined[image.Rgba[i + 1]];
            rgba[i + 2] = combined[image.Rgba[i + 2]];
            rgba[i + 3] = image.Rgba[i + 3];
        }

        return new DecodedImage(image.Width, image.Height, rgba);
    }
}
