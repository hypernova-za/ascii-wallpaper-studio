using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Mapping;

/// <summary>Maps each luminance pixel to a character by its position in the ramp. One pixel per grid cell,
/// since the grayscale image is already resized to the target grid dimensions.</summary>
public sealed class LuminanceAsciiMapper : IAsciiMapper
{
    public AsciiGrid Map(GrayscaleImage grayscale, AsciiCharacterSet characterSet)
    {
        if (string.IsNullOrEmpty(characterSet.Ramp))
        {
            throw new ArgumentException("Character set ramp must not be empty.", nameof(characterSet));
        }

        var grid = new AsciiGrid(grayscale.Width, grayscale.Height);
        var ramp = characterSet.Ramp;
        var lastIndex = ramp.Length - 1;

        for (var row = 0; row < grayscale.Height; row++)
        {
            for (var col = 0; col < grayscale.Width; col++)
            {
                var luminance = grayscale.Luminance[row * grayscale.Width + col];
                var rampIndex = luminance * lastIndex / 255;
                grid[row, col] = ramp[rampIndex];
            }
        }

        return grid;
    }
}
