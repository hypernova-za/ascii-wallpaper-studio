namespace ASCIIWallpaperStudio.Core.Models;

/// <summary>One luminance byte (0-255) per pixel, row-major. Dimensions match the target ASCII grid.</summary>
public sealed class GrayscaleImage
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Luminance { get; }

    public GrayscaleImage(int width, int height, byte[] luminance)
    {
        if (luminance.Length != width * height)
        {
            throw new ArgumentException(
                $"Expected {width * height} bytes for a {width}x{height} luminance buffer, got {luminance.Length}.",
                nameof(luminance));
        }

        Width = width;
        Height = height;
        Luminance = luminance;
    }
}
