using System.Runtime.InteropServices;
using ASCIIWallpaperStudio.Core.Models;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ASCIIWallpaperStudio.App.Imaging;

/// <summary>Converts a Core <see cref="DecodedImage"/> into an Avalonia bitmap for the Source Image preview.
/// Used as a fallback for formats SkiaSharp's codec can't decode (e.g. TIFF) even though the pipeline's own
/// ImageSharp-based loader handles them fine.</summary>
public static class DecodedImageBitmapFactory
{
    public static WriteableBitmap ToWriteableBitmap(DecodedImage decoded)
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(decoded.Width, decoded.Height),
            new Vector(96, 96),
            PixelFormats.Rgba8888,
            AlphaFormat.Unpremul);

        using var framebuffer = bitmap.Lock();
        CopyRgbaRows(decoded.Rgba, decoded.Width, decoded.Height, framebuffer.Address, framebuffer.RowBytes);
        return bitmap;
    }

    /// <summary>Pure pointer/array row copy, no Avalonia platform dependency -- factored out so it's
    /// unit-testable without a live Avalonia Application (which WriteableBitmap's constructor requires).
    /// The destination's row stride isn't guaranteed to equal width * 4 (can be platform-padded), so this
    /// copies row by row rather than as one flat block.</summary>
    internal static void CopyRgbaRows(byte[] source, int width, int height, IntPtr destination, int destinationRowBytes)
    {
        var sourceRowBytes = width * 4;
        for (var y = 0; y < height; y++)
        {
            Marshal.Copy(source, y * sourceRowBytes, IntPtr.Add(destination, y * destinationRowBytes), sourceRowBytes);
        }
    }
}
