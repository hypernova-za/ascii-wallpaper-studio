using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ASCIIWallpaperStudio.ImageProcessing;

/// <summary>Loads PNG/JPEG (and anything else ImageSharp's default format detection supports) into a DecodedImage.</summary>
public sealed class ImageSharpImageLoader : IImageLoader
{
    public async Task<DecodedImage> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        using var image = await Image.LoadAsync<Rgba32>(path, cancellationToken).ConfigureAwait(false);

        var rgba = new byte[image.Width * image.Height * 4];
        image.CopyPixelDataTo(rgba);

        return new DecodedImage(image.Width, image.Height, rgba);
    }
}
