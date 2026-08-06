using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ASCIIWallpaperStudio.ImageProcessing;

public sealed class ImageSharpImageCropper : IImageCropper
{
    public DecodedImage Crop(DecodedImage image, CropRect rect)
    {
        using var source = Image.LoadPixelData<Rgba32>(image.Rgba, image.Width, image.Height);
        source.Mutate(ctx => ctx.Crop(new Rectangle(rect.X, rect.Y, rect.Width, rect.Height)));

        var rgba = new byte[rect.Width * rect.Height * 4];
        source.CopyPixelDataTo(rgba);

        return new DecodedImage(rect.Width, rect.Height, rgba);
    }
}
