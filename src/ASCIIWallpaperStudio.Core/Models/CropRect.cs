namespace ASCIIWallpaperStudio.Core.Models;

/// <summary>Pixel-space crop rectangle within a source image.</summary>
public readonly record struct CropRect(int X, int Y, int Width, int Height);
