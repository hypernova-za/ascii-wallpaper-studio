using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Grayscale;

/// <summary>Converts to Rec. 709 luma. Assumes the image is already at the target grid size
/// (resize happens as its own earlier pipeline stage) — pure byte-array math, no imaging dependency.</summary>
public sealed class LuminanceGrayscaleConverter : IGrayscaleConverter
{
    public GrayscaleImage Convert(DecodedImage image)
    {
        var luminance = new byte[image.Width * image.Height];

        for (var i = 0; i < luminance.Length; i++)
        {
            var offset = i * 4;
            var r = image.Rgba[offset];
            var g = image.Rgba[offset + 1];
            var b = image.Rgba[offset + 2];
            var luma = 0.2126 * r + 0.7152 * g + 0.0722 * b;
            luminance[i] = (byte)Math.Clamp(Math.Round(luma), 0, 255);
        }

        return new GrayscaleImage(image.Width, image.Height, luminance);
    }
}
