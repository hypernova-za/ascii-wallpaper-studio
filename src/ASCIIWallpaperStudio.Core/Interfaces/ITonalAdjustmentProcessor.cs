using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface ITonalAdjustmentProcessor
{
    /// <summary>Applies contrast, then brightness, then gamma in a single pixel pass. Neutral values
    /// (contrast=1, brightness=0, gamma=1) skip the pass entirely and return the input unchanged.</summary>
    DecodedImage Apply(DecodedImage image, float contrast, float brightness, float gamma);
}
