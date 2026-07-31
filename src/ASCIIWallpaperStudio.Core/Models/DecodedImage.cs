namespace ASCIIWallpaperStudio.Core.Models;

/// <summary>Raw RGBA8888, row-major, 4 bytes per pixel. Kept free of any image-library types so Core has no imaging dependency.</summary>
public sealed class DecodedImage
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Rgba { get; }

    public DecodedImage(int width, int height, byte[] rgba)
    {
        if (rgba.Length != width * height * 4)
        {
            throw new ArgumentException(
                $"Expected {width * height * 4} bytes for a {width}x{height} RGBA image, got {rgba.Length}.",
                nameof(rgba));
        }

        Width = width;
        Height = height;
        Rgba = rgba;
    }
}
