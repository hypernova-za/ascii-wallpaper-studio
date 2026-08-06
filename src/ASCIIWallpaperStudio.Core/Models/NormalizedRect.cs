namespace ASCIIWallpaperStudio.Core.Models;

/// <summary>A crop rectangle in 0..1 coordinates relative to a source image, so it survives independently of
/// actual pixel resolution. Not validated on construction: interactive dragging passes through transient
/// out-of-bounds states before clamping happens downstream (see <see cref="Interfaces.ICropRectCalculator"/>).</summary>
public readonly record struct NormalizedRect(double X, double Y, double Width, double Height)
{
    public static NormalizedRect FullFrame { get; } = new(0, 0, 1, 1);
}
