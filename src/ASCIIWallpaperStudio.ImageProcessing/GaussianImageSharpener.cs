using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ASCIIWallpaperStudio.ImageProcessing;

public sealed class GaussianImageSharpener : IImageSharpener
{
    public DecodedImage Sharpen(DecodedImage image, float amount)
    {
        if (amount <= 0f)
        {
            return image;
        }

        using var source = Image.LoadPixelData<Rgba32>(image.Rgba, image.Width, image.Height);
        source.Mutate(ctx => ctx.GaussianSharpen(amount));

        var rgba = new byte[image.Width * image.Height * 4];
        source.CopyPixelDataTo(rgba);

        return new DecodedImage(image.Width, image.Height, rgba);
    }
}
