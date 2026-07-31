using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IGrayscaleConverter
{
    /// <summary>Converts to a luminance buffer. The image is assumed to already be at the target grid size.</summary>
    GrayscaleImage Convert(DecodedImage image);
}
