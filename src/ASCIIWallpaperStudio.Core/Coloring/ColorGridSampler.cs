using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Coloring;

/// <summary>Samples one color per grid cell, one pixel per cell, since the image is already resized to the
/// target grid dimensions by the time this runs. The resize's default bicubic resampler already produces an
/// area-weighted average of each cell's source region, so a direct per-pixel sample here is already the
/// "average color of that block" a colored-ASCII renderer wants — no extra blur/average pass needed. Alpha is
/// forced fully opaque regardless of the source's own alpha channel (see PipelineOptions.ColorMode docs).</summary>
public sealed class ColorGridSampler : IColorGridSampler
{
    public ColorGrid Sample(DecodedImage image)
    {
        var grid = new ColorGrid(image.Width, image.Height);

        for (var row = 0; row < image.Height; row++)
        {
            for (var col = 0; col < image.Width; col++)
            {
                var offset = (row * image.Width + col) * 4;
                var r = image.Rgba[offset];
                var g = image.Rgba[offset + 1];
                var b = image.Rgba[offset + 2];
                grid[row, col] = new RgbaColor(r, g, b, 255);
            }
        }

        return grid;
    }
}
