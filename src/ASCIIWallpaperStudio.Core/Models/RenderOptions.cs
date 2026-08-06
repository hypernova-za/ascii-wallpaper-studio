namespace ASCIIWallpaperStudio.Core.Models;

public sealed record RenderOptions(
    string FontFamily,
    float FontSize,
    RgbaColor TextColor,
    RgbaColor BackgroundColor,
    int? TargetWidth = null,
    int? TargetHeight = null,
    ColorGrid? CellColors = null);
