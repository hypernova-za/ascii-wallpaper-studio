using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IImageSharpener
{
    /// <summary>amount &lt;= 0 is a no-op that returns the image unchanged.</summary>
    DecodedImage Sharpen(DecodedImage image, float amount);
}
