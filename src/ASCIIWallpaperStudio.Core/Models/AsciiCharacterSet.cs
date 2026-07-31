namespace ASCIIWallpaperStudio.Core.Models;

/// <summary>A character ramp ordered darkest (index 0) to lightest (last index).</summary>
public sealed record AsciiCharacterSet(string Name, string Ramp)
{
    public static AsciiCharacterSet Classic { get; } = new("Classic", "@%#*+=-:.");

    public static AsciiCharacterSet Dense { get; } = new(
        "Dense",
        "@$B%8&WM#*oahkbdpqwmZO0QLCJUYXzcvunxrjft/\\|()1{}[]?-_+~<>i!lI;:,^`.");

    public static AsciiCharacterSet Blocks { get; } = new("Blocks", "█▓▒░");

    public static IReadOnlyList<AsciiCharacterSet> Presets { get; } = [Classic, Dense, Blocks];
}
