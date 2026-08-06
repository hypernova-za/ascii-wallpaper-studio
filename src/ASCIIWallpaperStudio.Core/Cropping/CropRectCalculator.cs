using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;

namespace ASCIIWallpaperStudio.Core.Cropping;

public sealed class CropRectCalculator : ICropRectCalculator
{
    public CropRect? Compute(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight, CropMode cropMode, NormalizedRect manualRect)
    {
        return cropMode switch
        {
            CropMode.Fit or CropMode.Stretch => null,
            CropMode.Fill or CropMode.Center => ComputeCenteredAspectCrop(sourceWidth, sourceHeight, targetWidth, targetHeight),
            CropMode.Manual => ComputeManualCrop(sourceWidth, sourceHeight, manualRect),
            _ => throw new ArgumentOutOfRangeException(nameof(cropMode), cropMode, null),
        };
    }

    private static CropRect ComputeCenteredAspectCrop(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight)
    {
        var sourceAspect = (double)sourceWidth / sourceHeight;
        var targetAspect = (double)targetWidth / targetHeight;

        int cropWidth, cropHeight;
        if (sourceAspect > targetAspect)
        {
            // Source is relatively wider than the target: keep full height, crop the sides.
            cropHeight = sourceHeight;
            cropWidth = Math.Clamp((int)Math.Round(sourceHeight * targetAspect), 1, sourceWidth);
        }
        else
        {
            // Source is relatively taller than (or equal to) the target: keep full width, crop top/bottom.
            cropWidth = sourceWidth;
            cropHeight = Math.Clamp((int)Math.Round(sourceWidth / targetAspect), 1, sourceHeight);
        }

        var cropX = (sourceWidth - cropWidth) / 2;
        var cropY = (sourceHeight - cropHeight) / 2;
        return new CropRect(cropX, cropY, cropWidth, cropHeight);
    }

    private static CropRect ComputeManualCrop(int sourceWidth, int sourceHeight, NormalizedRect manualRect)
    {
        var x = Math.Clamp((int)Math.Round(manualRect.X * sourceWidth), 0, sourceWidth - 1);
        var y = Math.Clamp((int)Math.Round(manualRect.Y * sourceHeight), 0, sourceHeight - 1);
        var width = Math.Clamp((int)Math.Round(manualRect.Width * sourceWidth), 1, sourceWidth - x);
        var height = Math.Clamp((int)Math.Round(manualRect.Height * sourceHeight), 1, sourceHeight - y);
        return new CropRect(x, y, width, height);
    }
}
