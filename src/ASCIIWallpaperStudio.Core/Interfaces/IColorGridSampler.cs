using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IColorGridSampler
{
    /// <summary>Samples one RGBA color per grid cell from the already-resized image.</summary>
    ColorGrid Sample(DecodedImage image);
}
