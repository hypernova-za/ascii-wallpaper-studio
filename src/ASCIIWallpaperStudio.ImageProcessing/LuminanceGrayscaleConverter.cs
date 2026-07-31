using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ASCIIWallpaperStudio.ImageProcessing;

/// <summary>Resizes to the target grid dimensions, then converts to Rec. 709 luma. Resizing first (rather than
/// averaging full-resolution pixels per cell) keeps this a single, simple pass for the M1 pipeline.</summary>
public sealed class LuminanceGrayscaleConverter : IGrayscaleConverter
{
    public GrayscaleImage Convert(DecodedImage image, int targetColumns, int targetRows)
    {
        using var source = Image.LoadPixelData<Rgba32>(image.Rgba, image.Width, image.Height);
        source.Mutate(ctx => ctx.Resize(targetColumns, targetRows));

        var luminance = new byte[targetColumns * targetRows];

        source.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < row.Length; x++)
                {
                    var pixel = row[x];
                    var luma = 0.2126 * pixel.R + 0.7152 * pixel.G + 0.0722 * pixel.B;
                    luminance[y * targetColumns + x] = (byte)Math.Clamp(Math.Round(luma), 0, 255);
                }
            }
        });

        return new GrayscaleImage(targetColumns, targetRows, luminance);
    }
}
