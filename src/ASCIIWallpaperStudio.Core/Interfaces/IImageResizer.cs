using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IImageResizer
{
    DecodedImage Resize(DecodedImage image, int targetWidth, int targetHeight);
}
