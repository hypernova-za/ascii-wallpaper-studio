using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ASCIIWallpaperStudio.ImageProcessing;

public sealed class ImageSharpImageResizer : IImageResizer
{
    public DecodedImage Resize(DecodedImage image, int targetWidth, int targetHeight)
    {
        using var source = Image.LoadPixelData<Rgba32>(image.Rgba, image.Width, image.Height);
        source.Mutate(ctx => ctx.Resize(targetWidth, targetHeight));

        var rgba = new byte[targetWidth * targetHeight * 4];
        source.CopyPixelDataTo(rgba);

        return new DecodedImage(targetWidth, targetHeight, rgba);
    }
}
