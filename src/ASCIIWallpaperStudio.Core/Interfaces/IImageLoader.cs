using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Interfaces;

public interface IImageLoader
{
    Task<DecodedImage> LoadAsync(string path, CancellationToken cancellationToken = default);
}
