namespace ASCIIWallpaperStudio.Core.Models;

public readonly record struct RgbaColor(byte R, byte G, byte B, byte A = 255)
{
    public static RgbaColor Black => new(0, 0, 0);
    public static RgbaColor White => new(255, 255, 255);
}
