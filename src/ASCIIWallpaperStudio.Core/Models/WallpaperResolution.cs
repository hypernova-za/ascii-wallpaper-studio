namespace ASCIIWallpaperStudio.Core.Models;

public sealed record WallpaperResolution(string Name, int Width, int Height)
{
    /// <summary>Sentinel: wallpaper mode is off, output uses the natural glyph-grid size (no crop, no target canvas).</summary>
    public static WallpaperResolution None { get; } = new("None (Natural Size)", 0, 0);

    /// <summary>Sentinel: the user supplies width/height directly instead of picking a preset.</summary>
    public static WallpaperResolution Custom { get; } = new("Custom", 0, 0);

    public static WallpaperResolution FullHd { get; } = new("1920x1080 (Full HD)", 1920, 1080);
    public static WallpaperResolution Qhd { get; } = new("2560x1440 (QHD)", 2560, 1440);
    public static WallpaperResolution Uhd4K { get; } = new("3840x2160 (4K UHD)", 3840, 2160);
    public static WallpaperResolution Uhd5K { get; } = new("5120x2880 (5K)", 5120, 2880);
    public static WallpaperResolution Uhd8K { get; } = new("7680x4320 (8K)", 7680, 4320);
    public static WallpaperResolution Ultrawide { get; } = new("3440x1440 (Ultrawide)", 3440, 1440);
    public static WallpaperResolution SuperUltrawide { get; } = new("5120x1440 (Super Ultrawide)", 5120, 1440);

    public static IReadOnlyList<WallpaperResolution> Presets { get; } =
        [FullHd, Qhd, Uhd4K, Uhd5K, Uhd8K, Ultrawide, SuperUltrawide];
}
