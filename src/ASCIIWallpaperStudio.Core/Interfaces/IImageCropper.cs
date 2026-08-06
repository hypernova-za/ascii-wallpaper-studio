using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IImageCropper
{
    DecodedImage Crop(DecodedImage image, CropRect rect);
}
