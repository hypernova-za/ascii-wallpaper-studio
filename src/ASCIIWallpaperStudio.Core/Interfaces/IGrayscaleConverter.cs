using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IGrayscaleConverter
{
    /// <summary>Resizes to the target grid dimensions and converts to a luminance buffer in one pass.</summary>
    GrayscaleImage Convert(DecodedImage image, int targetColumns, int targetRows);
}
