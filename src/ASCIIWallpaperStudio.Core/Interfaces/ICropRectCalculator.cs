using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface ICropRectCalculator
{
    /// <summary>Returns the pixel-space rect to crop the source to, or null if no crop is needed
    /// (<see cref="CropMode.Fit"/> and <see cref="CropMode.Stretch"/> keep the full source).</summary>
    CropRect? Compute(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight, CropMode cropMode, NormalizedRect manualRect);
}
